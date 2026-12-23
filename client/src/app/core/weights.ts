export const saatyScale = [
  ...Array.from({ length: 8 }, (_, i) => ({ value: 1 / (9 - i), label: '1/' + (9 - i) })),
  ...Array.from({ length: 9 }, (_, i) => ({ value: i + 1, label: String(i + 1) })),
];

// Principal eigenvector of the reciprocal matrix by power iteration.
export function pairwiseWeights(n: number, values: number[]): { weights: number[]; cr: number } | null {
  if (n !== 6 || values.length !== n * (n - 1) / 2 || values.some(v => !saatyScale.some(s => s.value === v))) return null;
  const a = Array.from({ length: n }, () => Array<number>(n).fill(1));
  let k = 0;
  for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) {
    a[i][j] = values[k++];
    a[j][i] = 1 / a[i][j];
  }
  const multiply = (w: number[]) => a.map(row => row.reduce((sum, value, j) => sum + value * w[j], 0));
  let w = Array<number>(n).fill(1 / n);
  for (let iteration = 0; iteration < 1000; iteration++) {
    const aw = multiply(w);
    const sum = aw.reduce((s, x) => s + x, 0);
    const next = aw.map(x => x / sum);
    const delta = Math.max(...next.map((v, i) => Math.abs(v - w[i])));
    w = next;
    if (delta < 1e-12) break;
  }
  const lambda = multiply(w).reduce((sum, v, i) => sum + v / w[i], 0) / n;
  return { weights: w, cr: Math.max(0, (lambda - n) / (n - 1) / 1.24) };
}
