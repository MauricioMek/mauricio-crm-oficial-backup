import { test, describe } from 'node:test';
import assert from 'node:assert';
import fs from 'node:fs';
import path from 'node:path';

describe('Demo Landing Pages & CRM Integration Tests', () => {
  const demos = [
    { name: 'clinica', slug: 'clinica-vida-saude', color: '#0ea5e9' },
    { name: 'academia', slug: 'kinetika-academia', color: '#f59e0b' },
    { name: 'imobiliaria', slug: 'solar-imobiliaria', color: '#8b5cf6' }
  ];

  for (const demo of demos) {
    test(`Demo ${demo.name} exists, binds to correct tenant slug and endpoint`, () => {
      const filePath = path.resolve('wwwroot', 'demos', demo.name, 'index.html');
      assert.ok(fs.existsSync(filePath), `File does not exist: ${filePath}`);

      const content = fs.readFileSync(filePath, 'utf8');
      assert.ok(content.includes(`meta name="tenant-slug" content="${demo.slug}"`), `Missing tenant-slug: ${demo.slug}`);
      assert.ok(content.includes('/api/public/leads'), `Does not submit to /api/public/leads`);
      assert.ok(content.includes(demo.color), `Missing primary brand color: ${demo.color}`);
    });
  }
});

