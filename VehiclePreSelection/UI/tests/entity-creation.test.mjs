import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('color event creation selects the archetype overload explicitly', async () => {
  const source = await readFile(new URL('../../Systems/RouteVehicleSelectionApplySystem.cs', import.meta.url), 'utf8');
  assert.match(source, /CreateEntity\(archetype:\s*m_ColorUpdateArchetype\)/);
});
