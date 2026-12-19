'use client';

import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Sessions } from './Sessions';
import { Profiles } from './Profiles';
import './access.css';

type Step = 'mobile' | 'verify' | 'register' | 'account';
type Consent = { proof: string; termsText: string; version: string };
const digits = (s: string) => s.replace(/[۰-۹٠-٩]/g, d => String(d.charCodeAt(0) & 15));
const titles = { mobile: 'ورود یا ثبت‌نام', verify: 'تأیید شماره موبایل', register: 'تکمیل ثبت‌نام', account: 'خوش آمدید' };
const actions = { mobile: 'دریافت کد ورود', verify: 'تأیید کد', register: 'ساخت حساب', account: 'خروج از حساب' };

export default function Page() {
  const [step, setStep] = useState<Step>('mobile');
  const [mobile, setMobile] = useState('');
  const [code, setCode] = useState('');
  const [challengeId, setId] = useState('');
  const [consent, setConsent] = useState<Consent>();
  const [accepted, setAccepted] = useState(false);
  const [busy, setBusy] = useState(true);
  const [error, setError] = useState('');
  const [resendAt, setResend] = useState(0);
  const [now, setNow] = useState(Date.now);
  const exit = useCallback(() => { setStep('mobile'); setError(''); setMobile(''); }, []);
  const wait = Math.max(0, Math.ceil((resendAt - now) / 1000));

  useEffect(() => {
    let current = true;
    async function check() {
      try {
        const response = await fetch('/api/v1/auth/me', { cache: 'no-store' });
        if (!current) return;
        if (response.ok) setStep('account');
        else if (response.status === 401) setStep('mobile');
        else throw new Error();
      } catch { if (current) setError('بررسی وضعیت ورود ممکن نشد.'); }
      finally { if (current) setBusy(false); }
    }
    void check();
    const timer = setInterval(() => setNow(Date.now()), 1000);
    const refresh = () => { if (document.visibilityState === 'visible' && step === 'account') void check(); };
    document.addEventListener('visibilitychange', refresh);
    return () => { current = false; clearInterval(timer); document.removeEventListener('visibilitychange', refresh); };
  }, [step === 'account']);

  function reset(next: Step) {
    setStep(next); setConsent(undefined); setAccepted(false); setCode(''); setId(''); setError('');
    if (next === 'account' || step === 'account') setMobile('');
  }
  async function submit(event?: FormEvent) {
    event?.preventDefault();
    if (busy) return;
    const op = !event || step === 'mobile' ? 'request' : step === 'account' ? 'logout' : step;
    const body = { mobile: digits(mobile.trim()), challengeId: challengeId || undefined };
    setBusy(true); setError('');
    try {
      const res = await fetch(`/api/v1/auth/${op}`, {
        method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Foxy-Store': '1' },
        body: JSON.stringify(op === 'logout' ? {} : op === 'request' ? { mobile: body.mobile } : op === 'verify'
          ? { ...body, code: digits(code) } : { ...body, accepted, proof: consent?.proof, version: consent?.version })
      });
      if (!res.ok) {
        setError(res.status === 429 ? 'تعداد درخواست‌ها زیاد است. کمی بعد دوباره تلاش کنید.' : res.status >= 500 ? 'سرویس ورود در دسترس نیست. بعداً تلاش کنید.' : op === 'request' ? 'شماره موبایل را بررسی کنید.' : op === 'register' ? 'اعتبار تأیید پایان یافته است. از ابتدا شروع کنید.' : 'کد معتبر نیست یا مهلت آن تمام شده است.');
        return;
      }
      if (op === 'logout') return reset('mobile');
      const data = await res.json();
      setCode('');
      if (data.challengeId) {
        setId(data.challengeId); setNow(Date.now()); setResend(Date.now() + data.resendIn * 1000); setStep('verify');
      } else if (data.proof) { setConsent(data); setStep('register'); }
      else if (data.accountId) reset('account');
      else throw new Error();
    } catch { setError('ارتباط برقرار نشد. اتصال را بررسی کنید.'); }
    finally { setBusy(false); }
  }

  return <main>
    <section aria-labelledby="title">
      <div className="brand" dir="ltr"><span>Foxy</span>Moda</div>
      <h1 id="title">{titles[step]}</h1>
      {step === 'account' && <Profiles onExit={exit} />}
      <form onSubmit={submit}>
        <fieldset disabled={busy}>
          {step === 'mobile' && <>
            <p>برای ادامه شماره موبایل خود را وارد کنید. اگر حساب ندارید، بعد از تأیید شماره می‌توانید ثبت‌نام کنید.</p>
            <label htmlFor="mobile">شماره موبایل</label>
            <input id="mobile" dir="ltr" type="tel" autoComplete="tel" required maxLength={32} placeholder="0912 000 0000" value={mobile} onChange={e => setMobile(e.target.value.replace(/\s/g, ''))} />
          </>}
          {step === 'verify' && <>
            <p>کد ارسال‌شده به <bdi dir="ltr">{mobile}</bdi> را وارد کنید. اعتبار کد دو دقیقه است.</p>
            <label htmlFor="code">کد شش‌رقمی</label>
            <input id="code" dir="ltr" inputMode="numeric" autoComplete="one-time-code" required minLength={6} maxLength={6} value={code} onChange={e => setCode(digits(e.target.value).replace(/\D/g, ''))} />
          </>}
          {step === 'register' && consent && <>
            <p>شماره تأیید شد. برای ساخت حساب، تا پنج دقیقه فرصت دارید.</p>
            <strong>شرایط استفاده · نسخهٔ <bdi>{consent.version}</bdi></strong>
            <p className="terms">{consent.termsText}</p>
            <label><input type="checkbox" required checked={accepted} onChange={e => setAccepted(e.target.checked)} /> شرایط را خواندم و می‌پذیرم.</label>
          </>}
          {step === 'account' && <Sessions onExit={exit} />}
          {error && <p role="alert">{error}</p>}
          <button className="primary" disabled={step === 'register' && !accepted}>{busy ? 'لطفاً صبر کنید…' : actions[step]}</button>
          {step === 'verify' && <button type="button" disabled={wait > 0} onClick={() => void submit()}>{wait ? `ارسال مجدد تا ${wait.toLocaleString('fa')} ثانیه` : 'ارسال مجدد کد'}</button>}
          {(step === 'verify' || step === 'register') && <button type="button" onClick={() => reset('mobile')}>بازگشت و ویرایش شماره</button>}
        </fieldset>
      </form>
    </section>
  </main>;
}
