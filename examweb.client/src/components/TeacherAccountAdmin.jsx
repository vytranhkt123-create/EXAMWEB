import { useEffect, useState } from 'react'
import { teachersApi } from '../services/api'
import { AdminTeacherClasses } from './AdminTeacherClasses'

const emptyForm = { username: '', displayName: '', password: '', receiveExistingClassroom: false }

export function TeacherAccountAdmin({ auth, onAuthFailure, onLogout, theme }) {
    const [section, setSection] = useState('accounts')
    const [managingClass, setManagingClass] = useState(false)
    const [form, setForm] = useState(emptyForm)
    const [canAssignExistingClassroom, setCanAssignExistingClassroom] = useState(false)
    const [saving, setSaving] = useState(false)
    const [error, setError] = useState('')
    const [createdTeacher, setCreatedTeacher] = useState(null)

    useEffect(() => {
        const controller = new AbortController()
        teachersApi('/setup', { signal: controller.signal })
            .then((setup) => {
                if (!controller.signal.aborted) setCanAssignExistingClassroom(setup.canAssignExistingClassroom)
            })
            .catch((err) => {
                if (!controller.signal.aborted && !onAuthFailure(err)) setError(err.message)
            })
        return () => controller.abort()
    }, [onAuthFailure])

    async function createTeacher(event) {
        event.preventDefault()
        setSaving(true)
        setError('')
        setCreatedTeacher(null)
        try {
            const teacher = await teachersApi('', {
                method: 'POST',
                body: JSON.stringify({ ...form, username: form.username.trim(), displayName: form.displayName.trim() }),
            })
            setCreatedTeacher(teacher)
            setForm(emptyForm)
            if (teacher.receivedExistingClassroom) setCanAssignExistingClassroom(false)
        } catch (err) {
            if (!onAuthFailure(err)) setError(err.message)
        } finally {
            setSaving(false)
        }
    }

    return (
        <main className={`app-shell teacher-account-admin theme-${theme}`}>
            <header className="teacher-account-header">
                <div>
                    <span className="eyebrow">Quản trị hệ thống</span>
                    <p>{auth.displayName || auth.username}</p>
                </div>
                <button className="ghost-button" onClick={onLogout} type="button">Đăng xuất</button>
            </header>

            <nav aria-label="Quản trị hệ thống" className="teacher-admin-nav">
                <button aria-pressed={section === 'accounts'} className="ghost-button" disabled={managingClass}
                    onClick={() => setSection('accounts')} type="button">Tài khoản giáo viên</button>
                <button aria-pressed={section === 'classes'} className="ghost-button" disabled={saving}
                    onClick={() => setSection('classes')} type="button">Lớp và học sinh</button>
            </nav>

            {section === 'classes' ? (
                <AdminTeacherClasses busy={managingClass} onAuthFailure={onAuthFailure} setBusy={setManagingClass} />
            ) : (
            <section aria-labelledby="teacher-account-title" className="teacher-account-card">
                <h1 id="teacher-account-title">Tạo tài khoản giáo viên</h1>
                {error && <p className="teacher-account-error" role="alert">{error}</p>}
                {createdTeacher && (
                    <div className="teacher-account-success" role="status">
                        <p>Đã tạo tài khoản <strong>{createdTeacher.username}</strong> cho {createdTeacher.displayName}.</p>
                        {createdTeacher.receivedExistingClassroom && <p>Đã chuyển dữ liệu lớp học cũ cho giáo viên này.</p>}
                    </div>
                )}
                <form onSubmit={createTeacher}>
                    <label>
                        Họ và tên
                        <input maxLength={120} onChange={(event) => setForm({ ...form, displayName: event.target.value })} required value={form.displayName} />
                    </label>
                    <label>
                        Tên đăng nhập
                        <input autoCapitalize="none" autoComplete="off" maxLength={80} minLength={3}
                            onChange={(event) => setForm({ ...form, username: event.target.value })} required value={form.username} />
                    </label>
                    <label>
                        Mật khẩu (ít nhất 12 ký tự)
                        <input autoComplete="new-password" maxLength={128} minLength={12}
                            onChange={(event) => setForm({ ...form, password: event.target.value })} required type="password" value={form.password} />
                    </label>
                    {canAssignExistingClassroom && (
                        <label className="teacher-account-transfer">
                            <input checked={form.receiveExistingClassroom}
                                onChange={(event) => setForm({ ...form, receiveExistingClassroom: event.target.checked })} type="checkbox" />
                            <span>
                                <strong>Chuyển dữ liệu lớp học cũ cho giáo viên này</strong>
                                <small>Lớp, học sinh, đề thi và kết quả từ phiên bản cũ chỉ có thể chuyển một lần.</small>
                            </span>
                        </label>
                    )}
                    <button className="primary-button" disabled={saving} type="submit">
                        {saving ? 'Đang tạo tài khoản…' : 'Tạo tài khoản'}
                    </button>
                </form>
            </section>
            )}
        </main>
    )
}
