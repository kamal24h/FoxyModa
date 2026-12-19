import { useEffect, useState } from 'react';

type Session = { id: string; current: boolean; createdAt: string; expiresAt: string };
const endpoint = '/api/v1/auth/me/sessions';
const format = new Intl.DateTimeFormat('fa-IR', { dateStyle: 'short', timeStyle: 'medium' });

export function Sessions({ onExit }: { onExit: () => void }) {
  const [rows, setRows] = useState<Session[]>([]);
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState('');
  const [revision, refresh] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    async function load() {
      setLoading(true);
      try {
        const res = await fetch(endpoint, { cache: 'no-store', signal: controller.signal });
        if (res.status === 401) return onExit();
        if (!res.ok) throw new Error();
        const data: Session[] = await res.json();
        if (!controller.signal.aborted) setRows(data);
      } catch {
        if (!controller.signal.aborted) setMessage('دریافت نشست‌ها ممکن نشد. کمی بعد دوباره تلاش کنید.');
      } finally { if (!controller.signal.aborted) setLoading(false); }
    }
    void load();
    return () => controller.abort();
  }, [revision, onExit]);

  useEffect(() => {
    if (!rows.length) return;
    const next = Math.min(...rows.map(row => Date.parse(row.expiresAt)));
    const timer = setTimeout(() => refresh(n => n + 1), Math.max(5000, next - Date.now() + 1000));
    return () => clearTimeout(timer);
  }, [rows]);

  async function revoke(row?: Session) {
    if (!window.confirm(row ? 'این نشست بسته شود؟' : 'از همهٔ نشست‌های فروشگاه، از جمله همین نشست، خارج می‌شوید. ادامه می‌دهید؟')) return;
    setLoading(true);
    try {
      const res = await fetch(row ? `${endpoint}/${row.id}` : '/api/v1/auth/logout-all', {
        method: row ? 'DELETE' : 'POST', headers: { 'X-Foxy-Store': '1' }
      });
      if (res.status === 401 || (res.ok && !row)) return onExit();
      if (!res.ok && res.status !== 404) throw new Error();
      setMessage(res.ok ? 'نشست بسته شد.' : 'این نشست دیگر فعال نیست.');
      refresh(n => n + 1);
    } catch { setMessage('بستن نشست تأیید نشد. فهرست را به‌روز کنید.'); setLoading(false); }
  }

  return <fieldset disabled={loading} className="sessions">
    <legend>نشست‌های فعال فروشگاه</legend>
    {rows.map(row => <div className="session" key={row.id}>
      <strong>{row.current ? 'نشست فعلی' : 'نشست دیگر'}</strong>
      <div>ورود: <time dateTime={row.createdAt}>{format.format(new Date(row.createdAt))}</time></div>
      <div>انقضا: <time dateTime={row.expiresAt}>{format.format(new Date(row.expiresAt))}</time></div>
      {!row.current && <button type="button" onClick={() => void revoke(row)}>بستن این نشست</button>}
    </div>)}
    <div role="status">{loading ? 'لطفاً صبر کنید…' : message}</div>
    <button type="button" onClick={() => { setMessage(''); refresh(n => n + 1); }}>به‌روزرسانی</button>
    <button type="button" onClick={() => void revoke()}>خروج از همهٔ نشست‌ها</button>
  </fieldset>;
}
