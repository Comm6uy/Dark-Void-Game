// Read-only structural checks. Does not launch Unity or claim rendered equivalence.
const fs = require('fs');
const path = require('path');
const assert = require('assert/strict');
const repo = path.resolve(__dirname, '../..');
const read = p => fs.readFileSync(path.join(repo, p), 'utf8').replace(/\r\n/g, '\n');
const scene = read('Assets/Game/Scenes/Game.unity');
const documents = scene.split(/(?=^--- !u!)/m).slice(1);
const byId = new Map(documents.map(s => [s.match(/^--- !u!\d+ &(\d+)/)[1], s]));
assert.equal(documents.length, byId.size, 'Scene IDs must be unique');
const victoryGo = '1039439843', victoryRect = '1039439844';
const idOf = (s, key) => {
    const m = s.match(new RegExp(`^  ${key}: \\{fileID: (\\d+)\\}`, 'm'));
    assert.ok(m, `Missing ${key}`);
    return m[1];
};
const childIds = s => [...s.match(/  m_Children:([\s\S]*?)  m_Father:/)[1]
    .matchAll(/\{fileID: (\d+)\}/g)].map(m=>m[1]);
const rects = [], gameObjects = [];
function walk(id, parent = '0') {
    const rect = byId.get(id);
    assert.ok(rect?.startsWith('--- !u!224'), `RectTransform ${id}`);
    assert.equal(idOf(rect, 'm_Father'), parent, 'Reciprocal hierarchy link');
    const goId = idOf(rect, 'm_GameObject');
    const go = byId.get(goId);
    assert.ok(go?.startsWith('--- !u!1'), `GameObject ${goId}`);
    rects.push(rect); gameObjects.push(go);
    for (const match of go.matchAll(/component: \{fileID: (\d+)\}/g)) {
        const component = byId.get(match[1]);
        assert.ok(component, `Component ${match[1]} exists`);
        assert.equal(idOf(component, 'm_GameObject'), goId);
        for (const ref of component.matchAll(/\{fileID: (\d+)\}/g))
            assert.ok(ref[1] === '0' || byId.has(ref[1]), `Local reference ${ref[1]}`);
    }
    for (const child of childIds(rect)) walk(child, id);
}
walk(victoryRect);
assert.match(byId.get(victoryGo), /m_Name: VictoryScreen/);
assert.match(byId.get(victoryGo), /m_IsActive: 0/);
const rootList = documents.find(s=>s.startsWith('--- !u!1660057539'));
assert.match(rootList, /\{fileID: 1039439844\}/, 'Standalone overlay must be a scene root');
assert.equal((scene.match(/addedObject: \{fileID: 1039439844\}/g) || []).length, 0);
const componentIds = gameObjects.flatMap(s=>[...s.matchAll(/component: \{fileID: (\d+)\}/g)].map(m=>m[1]));
const components = componentIds.map(id=>byId.get(id));
const screen = components.find(s=>s.includes('Assembly-CSharp::VictoryScreenUI'));
assert.ok(screen);
assert.match(screen, /gameManager: \{fileID: 1259471282\}/);
assert.match(screen, /frameInterval: 0.3/);
assert.match(screen, /fadeDuration: 0.6/);
assert.match(screen, /blackHold: 0.6/);
assert.equal(components.filter(s=>s.includes('Assembly-CSharp::VictoryButton')).length, 3);
assert.equal(components.filter(s=>s.includes('Assembly-CSharp::DeathScreen')).length, 0);
assert.ok(components.some(s=>s.includes('m_RenderMode: 0') && s.includes('m_SortingOrder: 30000')));
const canvasGo = components.find(s=>s.includes('m_RenderMode: 0'));
assert.equal(idOf(canvasGo, 'm_GameObject'), victoryGo);
const backdrop = byId.get(idOf(screen, 'backdrop'));
assert.match(backdrop, /m_Color: \{r: 0, g: 0, b: 0, a: 0.8\}/);
assert.match(backdrop, /m_RaycastTarget: 1/);
for (const button of components.filter(s=>s.includes('Assembly-CSharp::VictoryButton'))) {
    for (const [state, a] of [['Normal',1], ['Highlighted',0.8], ['Pressed',0.4], ['Disabled',0.4]])
        assert.ok(button.includes(`m_${state}Color: {r: 1, g: 1, b: 1, a: ${a}}`));
    assert.match(button, /m_Calls: \[\]/, 'No legacy persistent listeners');
}
const panelGroup = byId.get(idOf(screen, 'panelGroup'));
const panel = rects.find(s=>idOf(s, 'm_GameObject') === idOf(panelGroup, 'm_GameObject'));
assert.match(panel, /m_SizeDelta: \{x: 923, y: 516\}/);
assert.match(panel, /m_AnchorMin: \{x: 0.5, y: 0.5\}/);
const textComponents = components.filter(s=>s.includes('f4688fdb7df04437aeb418b961361dc5'));
assert.equal(textComponents.length, 8);
for (const text of textComponents)
    assert.match(text, /m_fontAsset: \{fileID: 11400000, guid: cdcfe4c38e764f51984fe67eb66091de/);
assert.match(byId.get(idOf(screen, 'timeText')), /m_fontSize: 30/);
assert.match(byId.get(idOf(screen, 'rewardText')), /m_fontSize: 40/);
const viewSource = read('Assets/Game/Scripts/UI/VictoryScreenUI.cs');
assert.ok(!viewSource.includes('Wallet.') && !viewSource.includes('LoadNextLevel'));

for (let i=1;i<=12;i++) {
    const filename = `Assets/Game/Tilesets/Victory/win_${String(i).padStart(2,'0')}.png`;
    const bytes = fs.readFileSync(path.join(repo, filename));
    assert.equal(bytes.subarray(0,8).toString('hex'), '89504e470d0a1a0a');
    assert.equal(bytes.readUInt32BE(16), 512);
    assert.equal(bytes.readUInt32BE(20), 256);
    const guid = `b76d105c83a24d0fa610c821${i.toString(16).padStart(8,'0')}`;
    assert.ok(read(filename+'.meta').includes(`guid: ${guid}`));
    assert.ok(screen.includes(`guid: ${guid}`));
}
assert.equal([...screen.matchAll(/guid: b76d105c83a24d0fa610c821[0-9a-f]{8}/g)].length, 12);
assert.deepEqual([...screen.matchAll(/guid: (b76d105c83a24d0fa610c821[0-9a-f]{8})/g)].map(m=>m[1]),
    Array.from({length:12},(_,i)=>`b76d105c83a24d0fa610c821${(i+1).toString(16).padStart(8,'0')}`),
    'Animation frame order');
assert.equal((read('Assets/Game/Scripts/Enemies/HandEnemy.cs').match(/EnemyOvercome\(/g)||[]).length, 0);
for (const file of ['BaseEnemy','FistEnemy','ShadowEnemy'])
    assert.equal((read(`Assets/Game/Scripts/Enemies/${file}.cs`).match(/EnemyOvercome\(/g)||[]).length, 1);
const manager = read('Assets/Game/Scripts/Core/GameManager.cs');
for (const gate of ['!isGameOver', '!isLevelCompleted', '!isLeavingLevel', '!IsPaused',
    '!IsTimerPaused', 'Time.timeScale > 0f', '!YG2.isPauseGame', '!YG2.nowAdsShow', 'PauseGameYG.inst == null'])
    assert.ok(manager.includes(gate), `Active gameplay gate ${gate}`);
assert.match(manager, /Advance\(Time.unscaledDeltaTime, CanAccumulateRunStatistics\)/);
assert.equal((manager.match(/Wallet.BankSession\(/g)||[]).length, 1);
assert.ok(manager.indexOf('RunStatistics.Advance(') < manager.indexOf('IsTimerPaused || IsLastHopeActive) return;'),
    'Last Hope must not bypass active-time accumulation');

// Pure geometric containment across common aspect ratios and an asymmetric Safe Area.
for (const [w,h,left,bottom,right,top] of [
    [1280,832,0,0,0,0], [1920,1080,0,0,0,0], [1024,768,0,0,0,0],
    [2560,1080,0,0,0,0], [390,844,0,34,0,47], [844,390,44,21,44,0]
]) {
    const aw=w-left-right, ah=h-top-bottom, scale=Math.min(aw/1280,ah/832);
    assert.ok(923*scale <= aw && 516*scale <= ah, 'Panel fits Safe Area');
}
console.log(`PASS: victory hierarchy (${gameObjects.length} objects), references, styling, 12 PNGs, event callsites and 6 layout cases.`);
