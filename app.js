const $ = id => document.getElementById(id);
const pagina = location.pathname.split('/').pop();

function tabela(titulo, linhas) {
  const h = document.createElement('h3'); h.textContent = titulo; $('lista').append(h);
  if (!linhas.length) return $('lista').append('Sem dados.');
  const t = document.createElement('table');
  [Object.keys(linhas[0]), ...linhas.map(Object.values)].forEach(l => {
    const tr = t.insertRow(); l.forEach(v => tr.insertCell().textContent = v);
  });
  $('lista').append(t);
}

async function carregar() {
  const d = await (await fetch('/api/dados')).json();
  $('lista').replaceChildren();
  if (pagina === 'perfil.html') tabela('Perfil', d.eu ? [d.eu] : []);
  if (['espacos.html', 'equipamentos.html', 'reserva.html', 'relatorios.html'].includes(pagina)) tabela('Espaços', d.espacos);
  if (pagina === 'equipamentos.html') tabela('Equipamentos', d.equipamentos);
  if (pagina === 'reserva.html') tabela('Reservas', d.reservas);
  if (pagina === 'ver_espacos.html') { document.querySelector("form table")?.remove(); tabela('Espaços', d.espacos); }
}

document.querySelectorAll('button[type=button]').forEach(b => b.onclick = async () => {
  if (b.id === 'cancelar') return location.href = 'index.html';
  const corpo = {};
  document.querySelectorAll('input,select').forEach(i => corpo[i.id] = i.value);
  const r = await fetch('/api/' + b.id, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
  const d = await r.json();
  await carregar();
  $('aviso').textContent = d.mensagem;
  if (d.tabelas) for (const [titulo, linhas] of Object.entries(d.tabelas)) tabela(titulo, linhas);
  if (d.ocupacao !== undefined) { $('totalReservas').textContent = d.total; $('taxaOcupacao').textContent = d.ocupacao + '%'; }
});
carregar();