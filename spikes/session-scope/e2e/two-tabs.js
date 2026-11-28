const { chromium } = require('playwright');

const url = process.argv[2] || 'http://127.0.0.1:5099/';
const text = async (page, sel) => (await page.textContent(sel)).trim();
const items = async (page) => page.$$eval('#notes li', els => els.map(e => e.textContent.trim()));

async function open(browser) {
  const context = await browser.newContext();
  const page = await context.newPage();
  await page.goto(url);
  await page.waitForFunction(() => document.querySelector('#session')?.textContent === 'circuit'
    && document.querySelector('#subscribed')?.textContent === 'True');
  return page;
}

async function add(page, title) {
  await page.fill('#title', title);
  await page.click('#add');
}

(async () => {
  const browser = await chromium.launch();
  const results = [];
  const check = (name, ok, detail) => { results.push({ name, ok, detail }); };
  try {
    const one = await open(browser);
    const two = await open(browser);
    const stamp = Date.now();

    await add(one, `A-${stamp}`);
    await one.waitForFunction(t => [...document.querySelectorAll('#notes li')].some(li => li.textContent.trim() === t), `A-${stamp}`, { timeout: 5000 });
    check('A: tab 1 shows its own note', true, await items(one));
    check('A: tab 1 trace is event,response', (await text(one, '#trace')).endsWith('event,response'), await text(one, '#trace'));
    check('A: tab 1 tally (EventTally<T>) is 1', (await text(one, '#tally')) === '1', await text(one, '#tally'));

    await two.waitForFunction(t => [...document.querySelectorAll('#notes li')].some(li => li.textContent.trim() === t), `A-${stamp}`, { timeout: 5000 });
    check('B: tab 2 shows the note of tab 1', true, await items(two));
    check('B: tab 2 tally is 1', (await text(two, '#tally')) === '1', await text(two, '#tally'));
    check('B: tab 2 trace has no response', (await text(two, '#trace')) === 'event', await text(two, '#trace'));

    await add(two, `B-${stamp}`);
    await one.waitForFunction(t => [...document.querySelectorAll('#notes li')].some(li => li.textContent.trim() === t), `B-${stamp}`, { timeout: 5000 });
    check('B: tab 1 shows the note of tab 2', true, await items(one));

    await two.context().close();
    await new Promise(r => setTimeout(r, 500));
    await add(one, `C-${stamp}`);
    await one.waitForFunction(t => [...document.querySelectorAll('#notes li')].some(li => li.textContent.trim() === t), `C-${stamp}`, { timeout: 5000 });
    check('B: tab 1 still works after tab 2 closed', true, await items(one));

    const burst = Array.from({ length: 10 }, (_, i) => `D${i}-${stamp}`);
    const three = await open(browser);
    for (const title of burst) {
      await add(one, title);
      await one.waitForFunction(t => [...document.querySelectorAll('#notes li')].some(li => li.textContent.trim() === t), title);
    }
    await three.waitForFunction(ts => ts.every(t => [...document.querySelectorAll('#notes li')].some(li => li.textContent.trim() === t)), burst, { timeout: 10000 })
      .catch(async e => { throw new Error(`${e.message} tab 3 has ${JSON.stringify(await items(three))}`); });
    check('B: tab 3 tally is 10', (await text(three, '#tally')) === '10', await text(three, '#tally'));
    const order = (await items(three)).filter(t => t.startsWith('D') && t.endsWith(`-${stamp}`));
    check('B: a new tab 3 gets a burst of 10 in order', JSON.stringify(order) === JSON.stringify(burst), order);
  } catch (e) {
    check('run', false, String(e));
  } finally {
    await browser.close();
  }
  for (const r of results) console.log(`${r.ok ? 'PASS' : 'FAIL'}  ${r.name}  ${JSON.stringify(r.detail)}`);
  process.exit(results.every(r => r.ok) ? 0 : 1);
})();
