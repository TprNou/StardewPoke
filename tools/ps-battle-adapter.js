const { BattleStream, getPlayerStreams } = require('./showdown/sim');
const readline = require('readline');
const streamsMap = new Map();
function write(obj) {
  process.stdout.write(JSON.stringify(obj) + '\n');
}
async function tapOutputs(battleId, omniscient) {
  for await (const chunk of omniscient) {
    write({ event: 'output', battleId, data: chunk });
  }
}
function startBattle(msg) {
  const battleId = msg.battleId || ('b_' + Date.now());
  const bs = new BattleStream();
  const streams = getPlayerStreams(bs);
  streamsMap.set(battleId, streams);
  const spec = { formatid: msg.format || 'gen9customgame' };
  const p1spec = { name: msg.p1?.id || 'p1', team: msg.p1?.team || '' };
  const p2spec = { name: msg.p2?.id || 'p2', team: msg.p2?.team || '' };
  streams.omniscient.write(`>start ${JSON.stringify(spec)}\n>player p1 ${JSON.stringify(p1spec)}\n>player p2 ${JSON.stringify(p2spec)}`);
  tapOutputs(battleId, streams.omniscient);
  write({ event: 'battle_started', battleId });
}
function choose(msg) {
  const streams = streamsMap.get(msg.battleId);
  if (!streams) return;
  const player = msg.player === 'p2' ? streams.p2 : streams.p1;
  player.write(msg.choice);
}
function endBattle(msg) {
  streamsMap.delete(msg.battleId);
}
const rl = readline.createInterface({ input: process.stdin, crlfDelay: Infinity });
rl.on('line', line => {
  if (!line) return;
  let msg;
  try { msg = JSON.parse(line); } catch { return; }
  switch (msg.action) {
    case 'start':
      startBattle(msg);
      break;
    case 'choose':
      choose(msg);
      break;
    case 'end':
      endBattle(msg);
      break;
    default:
      break;
  }
});
