import { test } from '@playwright/test';

test('debug computed styles', async ({ page, context }) => {
  await context.addCookies([{ name: 'x-sim-profile', value: 'P03', domain: 'localhost', path: '/' }]);
  await page.addInitScript(() => window.localStorage.setItem('edatadoc.simProfile', 'P03'));
  await page.goto('/#/missions/MIS-DEMO-01');
  await page.getByRole('heading', { name: /Espace mission/ }).waitFor();
  const info = await page.evaluate(() => {
    const statsRow = document.querySelector('.card .flex');
    const num = document.querySelector('.card .flex > div > div');
    const bar = document.querySelector('[role="img"][aria-label*="Progression"]');
    const cs = (el: Element | null) => (el ? getComputedStyle(el) : null);
    return {
      statsRowDisplay: cs(statsRow)?.display,
      statsRowClass: statsRow?.className,
      numFontSize: cs(num)?.fontSize,
      barHeight: cs(bar)?.height,
      barDisplay: cs(bar)?.display,
      sheetCount: document.styleSheets.length,
    };
  });
  console.log('DEBUG_INFO', JSON.stringify(info));
});
