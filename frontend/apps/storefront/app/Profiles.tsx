import { useEffect, useState, type FormEvent } from 'react';

type Profile = { id: string; label: string; isSelf: boolean };
type Account = {
  revision: string;
  profiles: Profile[];
  contacts: { kind: string; value: string; isPrimary: boolean }[];
};
const path = '/api/v1/auth/me/profiles';

export function Profiles({ onExit }: { onExit: () => void }) {
  const [data, setData] = useState<Account>();
  const [draft, edit] = useState<Profile>();
  const [refresh, reload] = useState(0);
  const [busy, setBusy] = useState(true);
  const [message, notify] = useState('');
  const [stale, setStale] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    async function load() {
      try {
        const response = await fetch(path, { cache: 'no-store', signal });
        if (response.status === 401) return onExit();
        if (!response.ok) throw new Error();
        const account: Account = await response.json();
        if (!signal.aborted) setData(account);
      } catch { if (!signal.aborted) notify('دریافت اطلاعات ممکن نشد. دوباره تلاش کنید.'); }
      finally { if (!signal.aborted) setBusy(false); }
    }
    void load();
    return () => controller.abort();
  }, [refresh, onExit]);

  async function save(event: FormEvent) {
    event.preventDefault();
    if (!draft || !data || busy || stale || !draft.label.trim()) return;
    setBusy(true); notify('');
    try {
      const response = await fetch(draft.id ? `${path}/${draft.id}/label` : path, {
        method: draft.id ? 'PUT' : 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Foxy-Store': '1' },
        body: JSON.stringify({ revision: data.revision, label: draft.label.trim(), isSelf: draft.isSelf })
      });
      if (response.status === 401) return onExit();
      if (response.status === 409 || response.status === 404) {
        setStale(true); return notify('اطلاعات تغییر کرده است. فهرست را به‌روز کنید و دوباره ویرایش کنید.');
      }
      if (response.status === 400) return notify('عنوان معتبر وارد کنید.');
      if (!response.ok) throw new Error();
      setData(await response.json()); edit(undefined); notify('پروفایل ذخیره شد.');
    } catch { notify('ذخیره تأیید نشد. ابتدا فهرست را به‌روز کنید.'); setStale(true); }
    finally { setBusy(false); }
  }

  return <form onSubmit={save}>
    <fieldset className="sessions" disabled={busy}>
      <legend>حساب و پروفایل‌های من</legend>
      {data?.contacts.map(c => <p key={c.kind + c.value}>{c.kind === 'Mobile' ? 'موبایل' : 'ایمیل'}{c.isPrimary && ' اصلی'} · <bdi dir="ltr">{c.value}</bdi></p>)}
      {data && <>
        <p>برای خودتان یا اعضای خانواده یک عنوان انتخاب کنید. نیازی به نام واقعی نیست.</p>
        {data.profiles.map(p => <div className="session" key={p.id}>
          <p><bdi>{p.label}</bdi> · {p.isSelf ? 'خودم' : 'خانواده'}</p>
          <button type="button" disabled={!!draft} aria-label={`ویرایش عنوان ${p.label}`} onClick={() => { edit(p); notify(''); }}>ویرایش عنوان</button>
        </div>)}
        {!draft ? <div>
          {!data.profiles.some(p => p.isSelf) && <button type="button" onClick={() => edit({ id: '', isSelf: true, label: '' })}>افزودن خودم</button>}
          <button type="button" onClick={() => edit({ id: '', isSelf: false, label: '' })}>افزودن عضو خانواده</button>
        </div> : <>
          <label htmlFor="profile-label">عنوان پروفایل {draft.isSelf ? 'خودم' : 'خانواده'}</label>
          <input id="profile-label" autoFocus required maxLength={120} value={draft.label} onChange={e => edit({ ...draft, label: e.target.value })} />
          <button className="primary" disabled={stale || !draft.label.trim()}>ذخیره عنوان</button>
          <button type="button" onClick={() => { edit(undefined); notify(''); setStale(false); }}>انصراف</button>
        </>}
      </>}
      <div role="status">{busy ? 'لطفاً صبر کنید…' : message}</div>
      {(!draft || stale) && <button type="button" onClick={() => {
        setBusy(true); edit(undefined); setStale(false); setData(undefined); notify(''); reload(n => n + 1);
      }}>به‌روزرسانی پروفایل‌ها</button>}
    </fieldset>
  </form>;
}
