"""Generate the runnable Postman collection from a compact list of scenarios."""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
items = []

def add(name, method, path, status=200, body=None, token='adminToken', script=''):
    auth = {'type': 'noauth'} if token is None else {
        'type': 'bearer', 'bearer': [{'key': 'token', 'value': '{{' + token + '}}', 'type': 'string'}]}
    request = {'method': method, 'url': '{{baseUrl}}' + path, 'auth': auth}
    if body is not None:
        request['header'] = [{'key': 'Content-Type', 'value': 'application/json'}]
        request['body'] = {'mode': 'raw', 'raw': json.dumps(body, ensure_ascii=False),
                           'options': {'raw': {'language': 'json'}}}
    item = {'name': f'[{status}] {name}', 'request': request}
    if script:
        item['event'] = [{'listen': 'test', 'script': {'type': 'text/javascript', 'exec': script.splitlines()}}]
    items.append(item)

save = lambda key: f'pm.collectionVariables.set("{key}", pm.response.json().id);'
fuel = {'name': ' АИ-95 тест ', 'fuelType': 'Бензин', 'description': 'Тест коллекции'}
station = {'name': ' Тестовая АЗС ', 'city': 'Москва', 'address': 'Тестовая улица, 1', 'organization': 'Тест'}
check = {'fuelGradeId': '{{fuelId}}', 'gasStationId': '{{stationId}}',
         'checkedAt': '2020-01-01T12:00:00+03:00', 'result': 'NotRecorded'}

add('Guest token', 'GET', '/api/auth/token', token=None,
    script='pm.collectionVariables.set("userToken", pm.response.json().token);')
add('Admin token', 'GET', '/api/auth/token/secret', token=None,
    script='pm.collectionVariables.set("adminToken", pm.response.json().token);')
add('Public fuel list', 'GET', '/api/fuel-grades', token=None)
add('Public station list', 'GET', '/api/gas-stations', token=None)
add('Public checks list', 'GET', '/api/quality-checks', token=None)
for path in ['/api/reports/station-summary', '/api/reports/failed-checks',
             '/api/reports/stations/1/checks', '/api/reports/fuel-grades/1/checks']:
    add('Reports require token', 'GET', path, 401, token=None)
add('Invalid token rejected', 'GET', '/api/reports/station-summary', 401, token='invalidToken')
add('Guest cannot create', 'POST', '/api/fuel-grades', 403, fuel, 'userToken')
add('Anonymous cannot create', 'POST', '/api/fuel-grades', 401, fuel, None)
add('Invalid fuel type', 'POST', '/api/fuel-grades', 400, {**fuel, 'fuelType': 'Газ'})
add('Whitespace name', 'POST', '/api/fuel-grades', 400, {**fuel, 'name': ' '})
add('Create fuel', 'POST', '/api/fuel-grades', 201, fuel, script=save('fuelId') + '\npm.test("Name trimmed", () => pm.expect(pm.response.json().name).to.eql("АИ-95 тест"));')
add('Read fuel', 'GET', '/api/fuel-grades/{{fuelId}}')
add('Update fuel', 'PUT', '/api/fuel-grades/{{fuelId}}', 204, {**fuel, 'description': 'Изменено'})
add('Guest cannot update', 'PUT', '/api/fuel-grades/{{fuelId}}', 403, fuel, 'userToken')
add('Create station', 'POST', '/api/gas-stations', 201, station, script=save('stationId'))
add('Read station', 'GET', '/api/gas-stations/{{stationId}}')
add('Update station', 'PUT', '/api/gas-stations/{{stationId}}', 204, {**station, 'address': 'Тестовая улица, 2'})
add('Station without checks in summary', 'GET', '/api/reports/station-summary', token='userToken',
    script='const row = pm.response.json().find(s => s.id == pm.collectionVariables.get("stationId"));\npm.test("Empty station counted", () => pm.expect(row.total).to.eql(0));')
add('Create pending check', 'POST', '/api/quality-checks', 201, check, script=save('pendingId'))
add('Create passed check for same pair', 'POST', '/api/quality-checks', 201, {**check, 'result': 'Passed'}, script=save('passedId'))
add('Create failed check for same pair', 'POST', '/api/quality-checks', 201,
    {**check, 'result': 'Failed', 'comment': 'Несоответствие в учебном примере'}, script=save('failedId'))
add('Read check and UTC conversion', 'GET', '/api/quality-checks/{{passedId}}',
    script='pm.test("UTC conversion", () => pm.expect(pm.response.json().checkedAtUtc).to.eql("2020-01-01T09:00:00Z"));')
add('Failed needs comment on create', 'POST', '/api/quality-checks', 400, {**check, 'result': 'Failed'})
add('Failed needs comment on update', 'PUT', '/api/quality-checks/{{passedId}}', 400, {**check, 'result': 'Failed'})
add('Rejected update preserved record', 'GET', '/api/quality-checks/{{passedId}}',
    script='pm.test("Result unchanged", () => pm.expect(pm.response.json().result).to.eql("Passed"));')
add('Update check', 'PUT', '/api/quality-checks/{{pendingId}}', 204, {**check, 'comment': 'Обновлён комментарий'})
add('Future date rejected', 'POST', '/api/quality-checks', 400, {**check, 'checkedAt': '9999-01-01T00:00:00Z'})
add('Missing date rejected', 'POST', '/api/quality-checks', 400, {k: v for k, v in check.items() if k != 'checkedAt'})
add('Unknown enum rejected', 'POST', '/api/quality-checks', 400, {**check, 'result': 'Unknown'})
add('Numeric enum rejected', 'POST', '/api/quality-checks', 400, {**check, 'result': 1})
add('Missing fuel reference', 'POST', '/api/quality-checks', 400, {**check, 'fuelGradeId': 2147483647})
add('Missing station reference', 'POST', '/api/quality-checks', 400, {**check, 'gasStationId': 2147483647})
add('Station report', 'GET', '/api/reports/stations/{{stationId}}/checks', token='userToken',
    script='pm.test("Three joined checks", () => { const rows = pm.response.json(); pm.expect(rows.length).to.eql(3); pm.expect(rows[0].fuel).to.eql("АИ-95 тест"); pm.expect(rows[0].station).to.eql("Тестовая АЗС"); });')
add('Fuel history', 'GET', '/api/reports/fuel-grades/{{fuelId}}/checks', token='userToken',
    script='pm.test("Fuel history", () => pm.expect(pm.response.json().length).to.eql(3));')
add('Failed report', 'GET', '/api/reports/failed-checks', token='userToken',
    script='pm.test("Failed check joined", () => pm.expect(pm.response.json().some(c => c.id == pm.collectionVariables.get("failedId") && c.result === "Failed")).to.eql(true));')
add('Station summary', 'GET', '/api/reports/station-summary', token='userToken',
    script='const row = pm.response.json().find(s => s.id == pm.collectionVariables.get("stationId"));\npm.test("Counts by result", () => { pm.expect(row.total).to.eql(3); pm.expect(row.passed).to.eql(1); pm.expect(row.failed).to.eql(1); pm.expect(row.notRecorded).to.eql(1); });')
add('Missing report parent', 'GET', '/api/reports/stations/2147483647/checks', 404, token='userToken')
add('Cannot delete referenced fuel', 'DELETE', '/api/fuel-grades/{{fuelId}}', 409)
add('Cannot delete referenced station', 'DELETE', '/api/gas-stations/{{stationId}}', 409)
add('Guest cannot delete', 'DELETE', '/api/quality-checks/{{passedId}}', 403, token='userToken')
for key in ['pendingId', 'passedId', 'failedId']:
    add('Delete test check', 'DELETE', '/api/quality-checks/{{' + key + '}}', 204)
add('Deleted check returns 404', 'GET', '/api/quality-checks/{{passedId}}', 404)
add('Delete test station', 'DELETE', '/api/gas-stations/{{stationId}}', 204)
add('Delete test fuel', 'DELETE', '/api/fuel-grades/{{fuelId}}', 204)
add('Deleted fuel returns 404', 'GET', '/api/fuel-grades/{{fuelId}}', 404)

collection = {
    'info': {'name': 'FuelQualitySereda Lab2', 'schema': 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json'},
    'variable': [{'key': k, 'value': v} for k, v in {'baseUrl': 'http://localhost:5139', 'invalidToken': 'invalid'}.items()],
    'event': [{'listen': 'test', 'script': {'type': 'text/javascript', 'exec': [
        'const expected = Number(pm.info.requestName.match(/^\\[(\\d+)\\]/)[1]);',
        'pm.test("HTTP " + expected, () => pm.response.to.have.status(expected));']}}],
    'item': items}
(root / 'postman/FuelQuality.postman_collection.json').write_text(
    json.dumps(collection, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(f'Generated {len(items)} requests.')
