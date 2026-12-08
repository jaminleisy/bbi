/**
 * Knoxville, Tennessee sales tax included in a tax-inclusive price.
 * Matches MoneyMath.KnoxvilleTaxFromInclusiveAmount: 7% state on the full
 * selling price, 2.25% local on the first $1,600, and 2.75% state single-article
 * tax from $1,600 to $3,200. Each computer or payment is one single article.
 *
 * Uses integer-cent math (AwayFromZero) so the result matches the server.
 * Brackets, as tax-inclusive totals: $1,748 (selling price $1,600) and
 * $3,504 (selling price $3,200).
 *   • through $1,748: pretax = amount × 400/437
 *   • through $3,504: pretax = (amount + 8) × 400/439
 *   • above $3,504: pretax = (amount − 80) × 100/107
 */
export function taxFromInclusiveAmount(amount: number | string | null | undefined): number | null {
  if (amount === null || amount === undefined || amount === '') return null;
  const n = typeof amount === 'string' ? Number(amount) : amount;
  if (Number.isNaN(n)) return null;

  const negative = n < 0;
  const totalCents = Math.round(Math.abs(n) * 100);
  let pretaxCents: number;
  if (totalCents <= 174_800) {
    pretaxCents = divRoundAwayFromZero(totalCents * 400, 437);
  } else if (totalCents <= 350_400) {
    pretaxCents = divRoundAwayFromZero((totalCents + 800) * 400, 439);
  } else {
    pretaxCents = divRoundAwayFromZero((totalCents - 8_000) * 100, 107);
  }
  const taxCents = totalCents - pretaxCents;
  return (negative ? -taxCents : taxCents) / 100;
}

/** Integer division rounded to nearest, ties away from zero (matches .NET MidpointRounding.AwayFromZero). */
function divRoundAwayFromZero(numer: number, denom: number): number {
  if (denom === 0) throw new Error('division by zero');
  const neg = numer < 0;
  const a = Math.abs(numer);
  const q = Math.floor(a / denom);
  const r = a % denom;
  const roundUp = r * 2 >= denom;
  const abs = q + (roundUp ? 1 : 0);
  return neg ? -abs : abs;
}
