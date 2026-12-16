import { cp, mkdir, rm } from 'node:fs/promises';
const source = new URL('../dist/client/browser/', import.meta.url);
const target = new URL('../../wwwroot/', import.meta.url);
await rm(target, { recursive: true, force: true });
await mkdir(target, { recursive: true });
await cp(source, target, { recursive: true });
console.log('Angular: wwwroot');
