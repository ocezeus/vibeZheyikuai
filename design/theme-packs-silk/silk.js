/* 上班工具箱 · 绢本 —— 七套主题 / 绢纹注入 / 时钟 */
(function () {
  var THEMES = [
    {
      id: 'zhusha', idx: '01', name: '朱砂金辉', en: 'ZHU SHA · GOLD',
      tag: '朱砂如印，金箔如昼。红绢上压一道旧金，<b>最提神</b>的一套 —— 需要一眼看见「还剩多久」的时候用它。',
      desc: '朱砂 · 金箔 · 乌檀',
      pal: [['朱砂红', '#B9412E'], ['金箔赭', '#D59B44'], ['月绢白', '#F4E7D2'], ['乌檀褐', '#4A2D26']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>标题 <b>霞鹜新致宋</b> · 数字 <b>Noto Serif SC</b>'
    },
    {
      id: 'qingjin', idx: '02', name: '青金月白', en: 'QING JIN · MOON',
      tag: '石青研开的静。蓝绢深浅叠着月白，金色只落在边线和数字上；<b>一整天开着也不吵</b>。',
      desc: '青金 · 月白 · 雾金',
      pal: [['青金蓝', '#2C4F8E'], ['月白', '#F3F0E7'], ['雾金', '#D1A156'], ['云灰', '#B5BBC8']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>蓝绢偏冷 · 适合浅色壁纸'
    },
    {
      id: 'shiliu', idx: '03', name: '石榴绯霞', en: 'SHI LIU · ROSY',
      tag: '石榴红化进藕荷粉，像傍晚的天。<b>柔和但不寡淡</b>，配浅色壁纸最好看。',
      desc: '石榴 · 藕荷 · 琥珀',
      pal: [['石榴绯', '#C84C5A'], ['藕荷粉', '#E9C2C8'], ['琥珀杏', '#DDA36A'], ['暖绢白', '#F6E8DB']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>粉绢最软 · 提醒卡也最温柔'
    },
    {
      id: 'kongque', idx: '04', name: '孔雀翠影', en: 'KONG QUE · PEACOCK',
      tag: '孔雀羽的绿压着豆青，茶褐做影。<b>清凉克制</b>，夏天和深色壁纸都合适。',
      desc: '孔雀 · 豆青 · 茶褐',
      pal: [['孔雀翠', '#1F7C6D'], ['豆青', '#8FB7A0'], ['象牙白', '#F1E7D6'], ['茶褐', '#7A5A3B']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>绿绢最静 · 长时间盯着最省眼'
    },
    {
      id: 'zitan', idx: '05', name: '紫檀香雾', en: 'ZI TAN · MIST',
      tag: '紫檀木色退成香雾，香槟金提亮。<b>最文房</b>的一套，晚上用最舒服。',
      desc: '紫檀 · 香槟 · 乳玉',
      pal: [['紫檀紫', '#6C4A79'], ['香槟金', '#D7BF8A'], ['雾粉灰', '#C9B7BC'], ['乳玉白', '#EFE8E0']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>紫绢最沉 · 夜里不刺眼'
    },
    {
      id: 'hupo', idx: '06', name: '琥珀秋赭', en: 'HU PO · AMBER',
      tag: '琥珀黄与秋赭，麦绢白透光。<b>暖到像下午四点的太阳</b>，秋冬首选。',
      desc: '琥珀 · 秋赭 · 麦绢',
      pal: [['琥珀黄', '#C98A2E'], ['秋赭', '#A85D2A'], ['麦绢白', '#F3DEC0'], ['墨青灰', '#4F5E67']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>琥珀最暖 · 冬天清晨最提气'
    },
    {
      id: 'baoxiang', idx: '07', name: '宝相青珊', en: 'BAO XIANG · CORAL',
      tag: '宝相花的青配珊瑚赭，鎏金米收边。<b>花纹感最强</b>，适合喜欢热闹一点的人。',
      desc: '宝相 · 珊瑚 · 鎏金',
      pal: [['宝相青', '#278C97'], ['珊瑚赭', '#C96B4D'], ['鎏金米', '#E7D7B3'], ['玄灰蓝', '#526174']],
      spec: '圆角 <b>16</b> · 金线 <b>1px</b> · 进度 <b>4px 金箔</b><br>青绿 + 珊瑚 · 与参考图 7/7 同源'
    }
  ];

  /* ------------------------------------------------------------ 宝相花 --- */
  /* 宝相花：8 片外瓣 + 8 片内瓣 + 8 颗蕊 */
  function peonySVG() {
    var petal = 'M0,-46 C15,-31 16,-13 0,-2 C-16,-13 -15,-31 0,-46Z';
    var inner = 'M0,-40 C10,-30 11,-16 0,-8 C-11,-16 -10,-30 0,-40Z';
    var s = '<svg class="peonySvg" viewBox="-50 -50 100 100" aria-hidden="true">';
    for (var i = 0; i < 8; i++) s += '<path transform="rotate(' + (i * 45) + ')" d="' + petal + '"/>';
    for (var j = 0; j < 8; j++) s += '<path transform="rotate(' + (j * 45 + 22.5) + ') scale(.66)" d="' + inner + '"/>';
    for (var k = 0; k < 8; k++) {
      s += '<circle class="pc" cx="' + (Math.sin(k * Math.PI / 4) * 15).toFixed(1) + '" cy="' + (-Math.cos(k * Math.PI / 4) * 15).toFixed(1) + '" r="1.6"/>';
    }
    s += '<circle class="pc" cx="0" cy="0" r="3.2"/></svg>';
    return s;
  }

  function paintPeony(root) {
    (root || document).querySelectorAll('.peony').forEach(function (el) {
      if (!el.firstChild) el.innerHTML = peonySVG();
    });
  }

  /* -------------------------------------------------------------- 数字 --- */
  function fmt(sec) {
    var h = Math.floor(sec / 3600), m = Math.floor(sec % 3600 / 60), s = sec % 60;
    return ('0' + h).slice(-2) + ':' + ('0' + m).slice(-2) + ':' + ('0' + s).slice(-2);
  }
  function digits(str) {
    return str.split('').map(function (c) {
      return c === ':' ? '<span class="c">:</span>' : '<span class="d">' + c + '</span>';
    }).join('');
  }

  /* ------------------------------------------------------------ 色卡卡 --- */
  function tileHtml(t, cls) {
    var label = cls === 'btile' ? t.name.slice(0, 2) : t.name;
    return '<div class="' + cls + '" data-theme="' + t.id + '" title="' + t.name + '">' +
      '<span>' + label + '</span></div>';
  }

  function galleryHtml(t) {
    var sw = t.pal.map(function (p) {
      return '<div class="gs"><i style="background:' + p[1] + '"></i><b>' + p[0] + '</b><span>' + p[1] + '</span></div>';
    }).join('');
    return '<article class="gcard" data-theme="' + t.id + '" data-t="' + t.id + '">' +
      '<div class="gidx">' + t.idx + ' / 07</div>' +
      '<div class="ghead"><div class="gtitle">' + t.name + '</div><div class="gsub">' + t.en + '</div>' +
        '<div class="grule"><i></i><u></u><i></i></div>' +
      '</div>' +
      '<div class="gmini"><span class="gdot"></span><span>距离下班</span><b>05:30:56</b><i></i></div>' +
      '<div class="gswatches">' + sw + '</div>' +
    '</article>';
  }

  /* 第 8 格：28 色索引（把七套 × 四色摆在一张纸上） */
  function colorIndexHtml() {
    var rows = THEMES.map(function (t) {
      var dots = t.pal.map(function (p) {
        return '<i style="background:' + p[1] + '" title="' + p[0] + ' ' + p[1] + '"></i>';
      }).join('');
      return '<div class="gcrow"><b>' + t.name.slice(0, 2) + '</b>' + dots + '<span>' + t.idx + '</span></div>';
    }).join('');
    return '<article class="gnote">' +
      '<div class="peony gnote-peony"></div>' +
      '<div class="gnum">28</div>' +
      '<div class="gnlabel">色 · 七套 × 四色</div>' +
      '<p>主色做绢面，深色做暗部，浅色做纸与字，金做线与进度。四色取完，其余都由它们推导。</p>' +
      '<div class="gcolorrows">' + rows + '</div>' +
    '</article>';
  }

  var ORDER = THEMES.map(function (t) { return t.id; });
  var BY = {};
  THEMES.forEach(function (t) { BY[t.id] = t; });

  /* ------------------------------------------------------------ 构建 UI --- */
  var tabs = document.getElementById('tabs');
  THEMES.forEach(function (t) {
    var b = document.createElement('button');
    b.className = 'tab';
    b.dataset.t = t.id;
    b.innerHTML = '<b>' + t.idx + '</b>' + t.name;
    b.addEventListener('click', function () { applyTheme(t.id); });
    tabs.appendChild(b);
  });

  document.getElementById('setGrid').innerHTML = THEMES.map(function (t) { return tileHtml(t, 'tile'); }).join('');
  document.getElementById('bubGrid').innerHTML = THEMES.map(function (t) { return tileHtml(t, 'btile'); }).join('');
  document.getElementById('galGrid').innerHTML = THEMES.map(galleryHtml).join('') + colorIndexHtml();

  document.getElementById('stripFlex').innerHTML = THEMES.map(function (t) {
    return '<div class="sitem" data-theme="' + t.id + '" data-t="' + t.id + '">' +
      '<div class="lbl"><u></u><b>' + t.idx + ' ' + t.name + '</b></div>' +
      '<div class="cbar silk-host" style="--p:76%">' +
        '<div class="r1"><span class="sealmark">班</span><span class="st">距离下班</span><span class="rt">18:00</span></div>' +
        '<div class="num">' + digits('05:30:56') + '</div>' +
        '<div class="pbar"><i></i></div>' +
      '</div></div>';
  }).join('');

  /* -------------------------------------------------------------- 切主题 --- */
  var cur = 'zhusha';

  function applyTheme(id) {
    if (!BY[id]) id = 'zhusha';
    cur = id;
    document.body.dataset.theme = id;

    Array.prototype.forEach.call(document.querySelectorAll('.tab'), function (b) {
      b.classList.toggle('on', b.dataset.t === id);
    });

    var t = BY[id];
    document.getElementById('tIdx').textContent = t.idx;
    document.getElementById('tName').textContent = t.name;
    document.getElementById('tEn').textContent = t.en;
    document.getElementById('tTag').innerHTML = t.tag;
    document.getElementById('tPal').innerHTML = t.pal.map(function (p) {
      return '<i style="background:' + p[1] + '" title="' + p[0] + ' ' + p[1] + '"></i>';
    }).join('');
    document.getElementById('tSpecs').innerHTML = t.spec + '<br>' + t.pal.map(function (p) { return p[0] + ' ' + p[1]; }).join(' · ');
    document.getElementById('curTheme').textContent = t.name;

    Array.prototype.forEach.call(document.querySelectorAll('.tile, .btile'), function (el) {
      el.classList.toggle('on', el.dataset.theme === id);
    });
    Array.prototype.forEach.call(document.querySelectorAll('.gcard'), function (el) {
      el.classList.toggle('on', el.dataset.theme === id);
    });

    if (location.hash.slice(1) !== id) {
      try { history.replaceState(null, '', '#' + id); } catch (e) { }
    }
    paintPeony(document);
  }

  /* ---------------------------------------------------------------- 时钟 --- */
  var big = 3 * 3600 + 7 * 60 + 33;
  var small = 5 * 3600 + 30 * 60 + 56;
  var elBig = document.getElementById('numBig');
  var elSmall = document.getElementById('numSmall');

  function tick() {
    big = big > 0 ? big - 1 : 12 * 3600;
    small = small > 0 ? small - 1 : 12 * 3600;
    elBig.innerHTML = digits(fmt(big));
    elSmall.innerHTML = digits(fmt(small));
  }

  /* ---------------------------------------------------------------- 启动 --- */
  document.getElementById('galGrid').addEventListener('click', function (e) {
    var card = e.target.closest('.gcard');
    if (card) applyTheme(card.dataset.t);
  });
  document.getElementById('stripFlex').addEventListener('click', function (e) {
    var it = e.target.closest('.sitem');
    if (it) applyTheme(it.dataset.t);
  });

  if (new URLSearchParams(location.search).get('only') === 'stage') {
    document.body.classList.add('stage-only');
  }

  var initial = (location.hash || '').slice(1);
  applyTheme(BY[initial] ? initial : 'zhusha');
  tick();
  setInterval(tick, 1000);

  document.addEventListener('keydown', function (e) {
    if (e.key !== 'ArrowRight' && e.key !== 'ArrowLeft') return;
    var i = ORDER.indexOf(cur);
    i = (i + (e.key === 'ArrowRight' ? 1 : ORDER.length - 1)) % ORDER.length;
    applyTheme(ORDER[i]);
  });

  window.applyTheme = applyTheme;
})();
