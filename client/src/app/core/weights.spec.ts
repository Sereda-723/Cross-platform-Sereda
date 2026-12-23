import { describe, expect, it } from 'vitest';
import { pairwiseWeights } from './weights';

describe('Saaty weights', () => {
  it('computes equal weights and zero inconsistency', () => {
    const result = pairwiseWeights(6, Array(15).fill(1))!;
    result.weights.forEach(w => expect(w).toBeCloseTo(1 / 6, 12));
    expect(result.cr).toBeCloseTo(0, 12);
  });
  it('computes an exact consistent preference', () => {
    const result = pairwiseWeights(6, [...Array(5).fill(3), ...Array(10).fill(1)])!;
    expect(result.weights[0]).toBeCloseTo(3 / 8, 10);
    expect(result.weights[5]).toBeCloseTo(1 / 8, 10);
    expect(result.cr).toBeCloseTo(0, 10);
  });
  it('detects inconsistent preferences and rejects invalid input', () => {
    const values = Array(15).fill(1);
    values[0] = 9; values[1] = 1 / 9; values[5] = 9;
    expect(pairwiseWeights(6, values)!.cr).toBeGreaterThan(0.1);
    expect(pairwiseWeights(6, Array(15).fill(0))).toBeNull();
  });
});
