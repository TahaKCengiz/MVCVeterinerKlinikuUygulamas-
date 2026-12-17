/* Türkçe ondalık biçimi, sunucudaki TurkceOndalikBinder ile aynı kurala tabidir. */
(function ($) {
  'use strict';
  function trNumber(value) {
    const text = String(value).trim();
    if (!/^[+-]?(?:[0-9]+|[0-9]{1,3}(?:\.[0-9]{3})+)(?:,[0-9]+)?$/.test(text)) return NaN;
    return Number(text.replace(/\./g, '').replace(',', '.'));
  }
  function bound(value) { return Number(String(value).replace(',', '.')); }
  function numberFor(input, value) { return input.dataset.trDecimal === 'true' ? trNumber(value) : Number(value); }
  // Standart jQuery Validation + Unobtrusive. Yalnızca ondalık alanları yerelleştir.
  const standard = !!($.validator && $.validator.unobtrusive);
  if (standard) {
    const methods = $.validator.methods;
    const originalNumber = methods.number, originalRange = methods.range;
    methods.number = function (value, element) {
      if (element.dataset.trDecimal !== 'true') return originalNumber.call(this, value, element);
      return this.optional(element) || Number.isFinite(trNumber(value));
    };
    methods.range = function (value, element, param) {
      if (element.dataset.trDecimal !== 'true') return originalRange.call(this, value, element, param);
      const n = trNumber(value);
      return this.optional(element) || (Number.isFinite(n) && n >= bound(param[0]) && n <= bound(param[1]));
    };
    $.validator.setDefaults({ignore: ':hidden:not(#HekimId):not(#Saat)'});
    $.extend($.validator.messages, {required:'Bu alan zorunludur.', number:'Geçerli sayı girin.', email:'Geçerli e-posta girin.', digits:'Yalnızca rakam girin.'});
  }
  // Çevrimdışı yedek: CDN/yerel paket yüklenemezse temel data-val denetimleri sürer.
  function error(input, msg) {
    const span = Array.from(input.form.querySelectorAll('[data-valmsg-for]')).find(x => x.dataset.valmsgFor === input.name);
    if (span) { span.textContent = msg; span.classList.toggle('field-validation-error', !!msg); span.classList.toggle('field-validation-valid', !msg); }
    input.classList.toggle('is-invalid', !!msg); return !msg;
  }
  function check(input) {
    if (input.disabled || input.type === 'checkbox' || input.type === 'file') return true;
    const d = input.dataset, v = input.value.trim(), n = numberFor(input, v); let msg = '';
    if (d.valRequired && !v) msg = d.valRequired;
    else if (v) {
      if ((d.valLengthMin && v.length < Number(d.valLengthMin)) || (d.valLengthMax && v.length > Number(d.valLengthMax))) msg = d.valLength || 'Uzunluk geçersiz.';
      else if (d.valEmail && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v)) msg = d.valEmail;
      else if ((d.valNumber || d.trDecimal === 'true') && !Number.isFinite(n)) msg = d.valNumber || 'Geçerli sayı girin.';
      else if (d.valRangeMin !== undefined && (!Number.isFinite(n) || n < bound(d.valRangeMin) || n > bound(d.valRangeMax))) msg = d.valRange;
      else if (d.valRegexPattern && !new RegExp('^(?:' + d.valRegexPattern + ')$').test(v)) msg = d.valRegex;
      else if (d.valEqualtoOther) { const other = input.form.elements[d.valEqualtoOther.replace(/^\*\./, '')]; if (other && input.value !== other.value) msg = d.valEqualto; }
    }
    return error(input, msg);
  }
  $(document).on('submit', 'form', function (e) {
    if (e.isDefaultPrevented()) return;
    const submit = e.originalEvent?.submitter;
    if (this.dataset.confirm && !confirm(this.dataset.confirm)) { e.preventDefault(); return; }
    if (submit?.dataset.confirmButton && !confirm(submit.dataset.confirmButton)) { e.preventDefault(); return; }
    if (standard || !this.classList.contains('validate-form') || submit?.formNoValidate) return;
    let valid = true;
    for (const input of this.querySelectorAll('[data-val=true]')) if (!check(input)) valid = false;
    if (!valid) { e.preventDefault(); this.querySelector('.is-invalid:not([type=hidden])')?.focus(); }
  });
  if (!standard) $(document).on('change input', '.validate-form [data-val=true]', function () { if (this.classList.contains('is-invalid') || this.classList.contains('input-validation-error')) check(this); });
  $(function () { const path = location.pathname.toLowerCase(); $('.panel-menu a').each(function () { if (this.pathname.toLowerCase() === path && this.search === location.search) this.classList.add('active'); }); });
})(jQuery);
