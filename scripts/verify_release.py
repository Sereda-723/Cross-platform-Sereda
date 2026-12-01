"""Run Postman against the published API, then verify data survives a restart."""
import argparse
import json
import os
from pathlib import Path
import shutil
import socket
import subprocess
import time
from urllib.error import URLError
from urllib.request import Request, urlopen

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--publish', default='artifacts/publish')
args = parser.parse_args()
publish = (root / args.publish).resolve()
with socket.socket() as sock:
    sock.bind(('127.0.0.1', 0))
    port = sock.getsockname()[1]
base_url = f'http://127.0.0.1:{port}'

def read_fuels():
    with urlopen(base_url + '/api/fuel-grades', timeout=5) as response:
        return json.load(response)

def write_fuel(method, path, data=None):
    with urlopen(base_url + '/api/auth/token/secret', timeout=5) as response:
        token = json.load(response)['token']
    body = json.dumps(data).encode('utf-8') if data is not None else None
    request = Request(base_url + path, data=body, method=method, headers={
        'Authorization': 'Bearer ' + token, 'Content-Type': 'application/json'})
    with urlopen(request, timeout=5) as response:
        return json.load(response) if response.status != 204 else None

def start():
    process = subprocess.Popen(
        [shutil.which('dotnet'), str(publish / 'FuelQualitySereda.dll'), '--urls', base_url],
        cwd=publish, stdout=log, stderr=subprocess.STDOUT)
    for _ in range(60):
        if process.poll() is not None:
            raise RuntimeError('API exited; inspect artifacts/api.log')
        try:
            read_fuels()
            return process
        except (URLError, TimeoutError):
            time.sleep(1)
    process.terminate()
    process.wait(timeout=10)
    raise RuntimeError('API did not start in 60 seconds')

def stop(process):
    process.terminate()
    try:
        process.wait(timeout=10)
    except subprocess.TimeoutExpired:
        process.kill()
        process.wait()

(root / 'artifacts').mkdir(exist_ok=True)
with (root / 'artifacts/api.log').open('w', encoding='utf-8') as log:
    process = start()
    try:
        subprocess.run([
            shutil.which('npx.cmd' if os.name == 'nt' else 'npx'), '--yes', 'newman@6.2.1', 'run',
            str(root / 'postman/FuelQuality.postman_collection.json'),
            '--env-var', 'baseUrl=' + base_url, '--bail'
        ], check=True)
        marker = write_fuel('POST', '/api/fuel-grades', {
            'name': 'Проверка перезапуска', 'fuelType': 'Бензин'})
        before = read_fuels()
    finally:
        stop(process)
    process = start()
    try:
        assert read_fuels() == before, 'Data changed after restart'
        write_fuel('DELETE', '/api/fuel-grades/' + str(marker['id']))
        print('PASS: published API retained a newly created record after restart')
    finally:
        stop(process)
