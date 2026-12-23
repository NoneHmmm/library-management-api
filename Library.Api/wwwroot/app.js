'use strict';
const $ = selector => document.querySelector(selector);
const tabs = {
  books: ['Kho sách', 'Thêm sách', 'Tên sách, tác giả hoặc ISBN', ['Tên sách','Tác giả','ISBN','Còn / Tổng']],
  readers: ['Độc giả', 'Thêm độc giả', 'Tên độc giả hoặc email', ['Họ tên','Email']],
  loans: ['Mượn trả', 'Tạo phiếu mượn', 'Tên sách hoặc độc giả', ['Tên sách','Độc giả','Ngày mượn','Hạn trả','Trạng thái']]
};
let tab = 'books', page = 1, requestId = 0, timer;
const size = 10;
const modal = $('dialog');
const search = $('#search');
const filter = $('#filter');
const date = value => new Date(value).toLocaleDateString('vi-VN');

function signOut() {
  sessionStorage.removeItem('token');
  requestId++;
  clearTimeout(timer);
  modal.close();
  $('#fields').replaceChildren();
  $('tbody').replaceChildren();
  search.value = '';
  $('#desk').hidden = true;
  $('#welcome').hidden = false;
  $('#password').type = 'password';
  $('#reveal').setAttribute('aria-pressed','false');
  $('#reveal').setAttribute('aria-label','Hiện mật khẩu');
  $('#login .error').textContent = '';
}

async function api(path, method = 'GET', data) {
  const headers = {'Content-Type':'application/json'};
  const token = sessionStorage.getItem('token');
  if (token) headers.Authorization = `Bearer ${token}`;
  const res = await fetch('/api/' + path, {method, headers, body: JSON.stringify(data)});
  if (res.status === 204) return;
  const body = await res.json().catch(() => ({}));
  if (res.ok) return body;
  if (res.status === 401) {
    if (!token) throw Error('Tên đăng nhập hoặc mật khẩu chưa đúng.');
    if (token === sessionStorage.getItem('token')) {
      signOut();
      $('#login .error').textContent = 'Phiên đã hết hạn. Vui lòng đăng nhập lại.';
    }
  }
  const messages = {400:'Vui lòng kiểm tra các trường đã nhập.',404:'Không tìm thấy dữ liệu.',429:'Thử lại sau một phút.'};
  throw Error(body.detail || messages[res.status] || 'Không thể thực hiện yêu cầu.');
}

$('#reveal').onclick = event => {
  const visible = $('#password').type === 'password';
  $('#password').type = visible ? 'text' : 'password';
  event.currentTarget.setAttribute('aria-label',visible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu');
  event.currentTarget.setAttribute('aria-pressed',String(visible));
};
$('#login').onsubmit = async event => {
  event.preventDefault();
  $('#login .primary').disabled = true;
  $('#login .error').textContent = '';
  try {
    const result = await api('auth/login','POST',Object.fromEntries(new FormData(event.target)));
    sessionStorage.setItem('token',result.accessToken);
    event.target.reset();
    openTab('books');
  } catch (err) { $('#login .error').textContent = err.message; }
  finally { $('#login .primary').disabled = false; }
};
$('#logout').onclick = signOut;

function openTab(key) {
  tab = key;
  $('#welcome').hidden = true;
  $('#desk').hidden = false;
  document.querySelectorAll('nav button').forEach(b => b.classList.toggle('active',b.dataset.tab === key));
  const [title,add,hint,columns] = tabs[key];
  $('#heading').textContent = title;
  $('#add').textContent = '+ ' + add;
  search.placeholder = 'Tìm theo ' + hint.toLowerCase();
  search.value = filter.value = '';
  filter.hidden = key !== 'loans';
  $('thead').replaceChildren();
  const row = $('thead').insertRow();
  for (const name of [...columns,'Thao tác']) {
    const th = document.createElement('th');
    th.textContent = name;
    row.append(th);
  }
  load(1);
}

function drawRow(item) {
  const row = $('tbody').insertRow();
  const late = !item.returnedAt && Date.parse(item.dueAt) < Date.now();
  const values = tab === 'books' ? [item.title,item.author,item.isbn,`${item.availableCopies} / ${item.totalCopies}`]
    : tab === 'readers' ? [item.name,item.email]
    : [item.title,item.readerName,date(item.borrowedAt),date(item.dueAt),
      item.returnedAt ? 'Đã trả ' + date(item.returnedAt) : late ? 'Quá hạn' : 'Đang mượn'];
  for (const value of values) row.insertCell().textContent = value;
  if (late) row.lastChild.className = 'danger';
  const actions = row.insertCell();
  function button(label, action) {
    const b = document.createElement('button');
    b.textContent = label;
    if (action === 'delete') b.className = 'danger';
    b.onclick = () => edit(action,item);
    actions.append(b);
  }
  if (tab !== 'loans') {
    button('Sửa','update');
    button('Xóa','delete');
  } else if (!item.returnedAt) button('Trả sách','return');
}

async function load(number) {
  clearTimeout(timer);
  const id = ++requestId;
  const params = new URLSearchParams({page:number,pageSize:size,search:search.value.trim()});
  if (tab === 'loans' && filter.value) params.set('active',filter.value);
  $('tbody').replaceChildren();
  $('#message').textContent = 'Đang tải…';
  $('#count').textContent = '';
  $('#prev').disabled = $('#next').disabled = true;
  try {
    const result = await api(`${tab}?${params}`);
    if (id !== requestId) return;
    if (!result.items.length && number > 1) return load(number-1);
    page = number;
    $('#message').textContent = result.items.length ? '' : 'Không có dữ liệu.';
    result.items.forEach(drawRow);
    $('#count').textContent = `${result.total} kết quả · Trang ${page}/${Math.max(1,Math.ceil(result.total/size))}`;
    $('#prev').disabled = page === 1;
    $('#next').disabled = page * size >= result.total;
  } catch (err) { if (id === requestId) $('#message').textContent = err.message; }
}

document.querySelectorAll('nav button').forEach(b => b.onclick = () => openTab(b.dataset.tab));
$('#prev').onclick = () => load(page-1);
$('#next').onclick = () => load(page+1);
search.oninput = () => {
  clearTimeout(timer);
  timer = setTimeout(() => load(1),250);
};
filter.onchange = () => load(1);
$('#add').onclick = () => edit('create');
$('#cancel').onclick = () => modal.close();
modal.oncancel = e => { if ($('#save').disabled) e.preventDefault(); };

function field(label,name,props) {
  const wrapper = document.createElement('label');
  wrapper.textContent = label;
  const input = document.createElement('input');
  Object.assign(input,{name,required:true},props);
  wrapper.append(input);
  $('#fields').append(wrapper);
  return wrapper;
}

function picker(key,name,label) {
  const wrapper = field(label,'',{type:'search',placeholder:'Nhập để tìm kiếm',required:false,maxLength:150});
  const input = wrapper.querySelector('input');
  const select = document.createElement('select');
  select.name = name;
  select.required = true;
  select.setAttribute('aria-label','Chọn '+label.toLowerCase());
  $('#fields').append(select);
  let timeout, seq = 0;
  function refresh(delay) {
    const current = ++seq;
    clearTimeout(timeout);
    select.replaceChildren(new Option('Đang tải…',''));
    timeout = setTimeout(async () => {
      if (!modal.open || !select.isConnected) return;
      try {
        const {items,total} = await api(`${key}?pageSize=50&search=${encodeURIComponent(input.value.trim())}`);
        if (seq !== current) return;
        const hint = total > 50 ? '50 kết quả đầu tiên, nhập thêm để lọc' : 'Chọn '+label.toLowerCase();
        select.replaceChildren(new Option(total ? hint : 'Không tìm thấy kết quả',''));
        for (const item of items) {
          const option = new Option(key === 'books' ? `${item.title} · ${item.isbn} (còn ${item.availableCopies})`
            : `${item.name} · ${item.email}`,item.id);
          option.disabled = item.availableCopies === 0;
          select.add(option);
        }
      } catch (err) { if (seq === current) select.replaceChildren(new Option(err.message,'')); }
    },delay);
  }
  input.oninput = () => refresh(250);
  refresh(0);
}

function edit(action,item = {}) {
  const confirm = action === 'delete' || action === 'return';
  const titles = {create:tabs[tab][1],update:tab === 'books' ? 'Sửa sách' : 'Sửa độc giả',delete:'Xóa',return:'Trả sách'};
  $('h2').textContent = titles[action];
  $('#save').textContent = confirm ? titles[action] : 'Lưu';
  $('#editor .error').textContent = '';
  $('#fields').replaceChildren();
  if (confirm) {
    const p = document.createElement('p');
    p.textContent = action === 'delete' ? `Xóa “${item.title || item.name}”?` : `Xác nhận ${item.readerName} đã trả “${item.title}”?`;
    $('#fields').append(p);
  } else if (tab === 'books') {
    field('Tên sách','title',{value:item.title || '',maxLength:250});
    field('Tác giả','author',{value:item.author || '',maxLength:150});
    field('ISBN (10 hoặc 13 ký tự)','isbn',{value:item.isbn || '',pattern:'[0-9]{9}[0-9Xx]|[0-9]{13}'});
    field('Số bản','totalCopies',{type:'number',min:1,max:1000000,value:item.totalCopies || 1});
  } else if (tab === 'readers') {
    field('Họ tên','name',{value:item.name || '',maxLength:150});
    field('Email','email',{type:'email',value:item.email || '',maxLength:254});
  } else {
    picker('books','bookId','Sách');
    picker('readers','readerId','Độc giả');
  }
  modal.showModal();
  $('#editor').onsubmit = async event => {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(event.target));
    for (const key of ['bookId','readerId','totalCopies']) if (key in data) data[key] = Number(data[key]);
    $('#save').disabled = $('#cancel').disabled = true;
    try {
      const path = tab + (item.id ? '/'+item.id : '') + (action === 'return' ? '/return' : '');
      const method = {create:'POST',update:'PUT',delete:'DELETE',return:'POST'}[action];
      await api(path,method,confirm ? undefined : data);
      modal.close();
      if (action === 'create') {
        search.value = filter.value = '';
        page = 1;
      }
      load(page);
    } catch (err) { $('#editor .error').textContent = err.message; }
    finally { $('#save').disabled = $('#cancel').disabled = false; }
  };
}
if (sessionStorage.getItem('token')) openTab('books');
