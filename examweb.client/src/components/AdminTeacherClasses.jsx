import { useEffect, useState } from 'react'
import { teachersApi } from '../services/api'

export function AdminTeacherClasses({ busy, onAuthFailure, setBusy }) {
    const [teachers, setTeachers] = useState(null)
    const [teacherId, setTeacherId] = useState('')
    const [error, setError] = useState('')

    useEffect(() => {
        const controller = new AbortController()
        teachersApi('', { signal: controller.signal })
            .then((data) => {
                if (!controller.signal.aborted) setTeachers(data)
            })
            .catch((err) => {
                if (!controller.signal.aborted && !onAuthFailure(err)) setError(err.message)
            })
        return () => controller.abort()
    }, [onAuthFailure])

    return (
        <section aria-labelledby="admin-classes-title" className="teacher-account-card admin-classes-card">
            <h1 id="admin-classes-title">Lớp và học sinh</h1>
            {error && <p className="teacher-account-error" role="alert">{error}</p>}
            {!teachers && !error && <p role="status">Đang tải danh sách giáo viên…</p>}
            {teachers?.length === 0 && <p>Hãy tạo tài khoản giáo viên để quản lý lớp.</p>}
            {teachers?.length > 0 && (
                <label className="admin-teacher-picker">
                    Giáo viên
                    <select disabled={busy} onChange={(event) => setTeacherId(event.target.value)} value={teacherId}>
                        <option value="">Chọn giáo viên</option>
                        {teachers.map((teacher) => (
                            <option key={teacher.id} value={teacher.id}>{teacher.displayName} · {teacher.username}</option>
                        ))}
                    </select>
                </label>
            )}
            {teacherId && (
                <TeacherClassWorkspace busy={busy} key={teacherId} onAuthFailure={onAuthFailure} setBusy={setBusy} teacherId={teacherId} />
            )}
        </section>
    )
}

function TeacherClassWorkspace({ busy, onAuthFailure, setBusy, teacherId }) {
    const [data, setData] = useState(null)
    const [classId, setClassId] = useState(null)
    const [classForm, setClassForm] = useState(null)
    const [studentForm, setStudentForm] = useState(null)
    const [credentials, setCredentials] = useState(null)
    const [error, setError] = useState('')
    const [notice, setNotice] = useState('')
    const base = `/${teacherId}/classes`
    const activeClass = data?.classes.find((room) => room.id === classId)
    const members = activeClass ? data.students.filter((student) => activeClass.memberAccountIds.includes(student.id)) : []
    const available = activeClass ? data.students.filter((student) => !activeClass.memberAccountIds.includes(student.id)) : []

    useEffect(() => {
        const controller = new AbortController()
        teachersApi(base, { signal: controller.signal })
            .then((result) => {
                if (!controller.signal.aborted) {
                    setData(result)
                    setClassId(result.classes[0]?.id ?? null)
                }
            })
            .catch((err) => {
                if (!controller.signal.aborted && !onAuthFailure(err)) setError(err.message)
            })
        return () => controller.abort()
    }, [base, onAuthFailure])

    async function runAction(path, method, body, message, onSuccess) {
        setBusy(true)
        setError('')
        setNotice('')
        try {
            const result = await teachersApi(`${base}${path}`, {
                method,
                ...(body && { body: JSON.stringify(body) }),
            })
            onSuccess?.(result)
            setNotice(message)
            try {
                setData(await teachersApi(base))
            } catch (err) {
                if (!onAuthFailure(err)) setError('Đã lưu thao tác. Tải lại trang để thấy dữ liệu mới.')
            }
        } catch (err) {
            if (!onAuthFailure(err)) setError(err.message)
        } finally {
            setBusy(false)
        }
    }

    function selectClass(id) {
        setClassId(id)
        setClassForm(null)
        setStudentForm(null)
        setCredentials(null)
        setError('')
        setNotice('')
    }

    async function saveClass(event) {
        event.preventDefault()
        const form = new FormData(event.currentTarget)
        const name = form.get('name').trim()
        if (!name) return
        await runAction(classForm.id ? `/${classForm.id}` : '', classForm.id ? 'PUT' : 'POST',
            { name, description: form.get('description').trim() }, 'Đã lưu thông tin lớp.',
            (room) => selectClass(room.id))
    }

    async function saveStudent(event) {
        event.preventDefault()
        const form = new FormData(event.currentTarget)
        const name = form.get('name').trim()
        if (!name) return
        const editing = Boolean(studentForm.id)
        await runAction(`/${classId}/students${editing ? `/${studentForm.id}` : ''}`, editing ? 'PUT' : 'POST', {
            [editing ? 'displayName' : 'fullName']: name,
            grade: form.get('grade').trim(),
            className: form.get('className').trim(),
        }, editing ? 'Đã cập nhật hồ sơ học sinh.' : 'Đã tạo tài khoản và thêm học sinh vào lớp.', (student) => {
            setStudentForm(null)
            if (!editing) setCredentials(student)
        })
    }

    async function enrollStudent(event) {
        event.preventDefault()
        const form = event.currentTarget
        const id = new FormData(form).get('student')
        if (!id) return
        await runAction(`/${classId}/students/${id}/membership`, 'PUT', null, 'Đã thêm học sinh vào lớp.', () => form.reset())
    }

    return (
        <>
            {error && <p className="teacher-account-error" role="alert">{error}</p>}
            {notice && <p className="admin-class-notice" role="status">{notice}</p>}
            {!data && !error && <p role="status">Đang tải lớp và học sinh…</p>}
            {data && (
                <div className="admin-class-layout">
                    <aside aria-label="Danh sách lớp">
                        <button className="primary-button" disabled={busy} onClick={() => setClassForm({})} type="button">Tạo lớp</button>
                        {data.classes.length === 0 && <p>Giáo viên này chưa có lớp.</p>}
                        <div className="admin-class-list">
                            {data.classes.map((room) => (
                                <button aria-pressed={classId === room.id && (!classForm || classForm.id === room.id)}
                                    className="ghost-button" disabled={busy} key={room.id} onClick={() => selectClass(room.id)} type="button">
                                    <strong>{room.name}</strong>
                                    <small>{room.memberAccountIds.length} học sinh</small>
                                </button>
                            ))}
                        </div>
                    </aside>

                    <div className="admin-class-detail">
                        {classForm ? (
                            <form key={classForm.id ?? 'new-class'} onSubmit={saveClass}>
                                <h2>{classForm.id ? 'Sửa thông tin lớp' : 'Tạo lớp'}</h2>
                                <label>Tên lớp<input defaultValue={classForm.name} maxLength={180} name="name" required /></label>
                                <label>Mô tả<textarea defaultValue={classForm.description ?? ''} maxLength={1000} name="description" rows={3} /></label>
                                <div className="admin-class-actions">
                                    <button className="primary-button" disabled={busy} type="submit">Lưu lớp</button>
                                    <button className="ghost-button" disabled={busy} onClick={() => setClassForm(null)} type="button">Hủy</button>
                                </div>
                            </form>
                        ) : activeClass ? (
                            <>
                                <div className="admin-class-heading">
                                    <div>
                                        <h2>{activeClass.name}</h2>
                                        {activeClass.description && <p>{activeClass.description}</p>}
                                    </div>
                                    <div className="admin-class-actions">
                                        <button className="ghost-button" disabled={busy} onClick={() => setClassForm(activeClass)} type="button">Sửa lớp</button>
                                        <button className="ghost-button admin-class-danger" disabled={busy} onClick={() => {
                                            if (window.confirm(`Xóa lớp “${activeClass.name}” và danh sách thành viên của lớp?`)) {
                                                runAction(`/${classId}`, 'DELETE', null, 'Đã xóa lớp.', () => selectClass(null))
                                            }
                                        }} type="button">Xóa lớp</button>
                                    </div>
                                </div>

                                <div className="admin-class-heading">
                                    <h3>Học sinh trong lớp ({members.length})</h3>
                                    <button className="ghost-button" disabled={busy} onClick={() => setStudentForm({})} type="button">Tạo học sinh</button>
                                </div>

                                {credentials && (
                                    <div className="teacher-account-success">
                                        <p><strong>{credentials.displayName}</strong> · <code>{credentials.username}</code></p>
                                        <p>Mật khẩu <code>{credentials.initialPassword}</code></p>
                                        <button className="ghost-button" onClick={() => setCredentials(null)} type="button">Ẩn thông tin đăng nhập</button>
                                    </div>
                                )}
                                {studentForm && (
                                    <form className="admin-student-form" key={studentForm.id ?? 'new-student'} onSubmit={saveStudent}>
                                        <h4>{studentForm.id ? 'Sửa hồ sơ học sinh' : 'Tạo tài khoản học sinh trong lớp'}</h4>
                                        <label>Họ và tên<input defaultValue={studentForm.displayName} maxLength={120} name="name" required /></label>
                                        <div className="admin-student-fields">
                                            <label>Khối<input defaultValue={studentForm.grade ?? ''} maxLength={20} name="grade" /></label>
                                            <label>Lớp ghi trên hồ sơ<input defaultValue={studentForm.className ?? ''} maxLength={30} name="className" /></label>
                                        </div>
                                        <div className="admin-class-actions">
                                            <button className="primary-button" disabled={busy} type="submit">Lưu học sinh</button>
                                            <button className="ghost-button" disabled={busy} onClick={() => setStudentForm(null)} type="button">Hủy</button>
                                        </div>
                                    </form>
                                )}

                                {available.length > 0 && (
                                    <form className="admin-enroll-form" onSubmit={enrollStudent}>
                                        <label>
                                            Học sinh đã có tài khoản
                                            <select name="student" required>
                                                <option value="">Chọn học sinh</option>
                                                {available.map((student) => (
                                                    <option key={student.id} value={student.id}>{student.displayName} · {student.username}</option>
                                                ))}
                                            </select>
                                        </label>
                                        <button className="ghost-button" disabled={busy} type="submit">Thêm vào lớp</button>
                                    </form>
                                )}

                                {members.length === 0 ? <p>Lớp chưa có học sinh.</p> : (
                                    <ul className="admin-class-roster">
                                        {members.map((student) => (
                                            <li key={student.id}>
                                                <div>
                                                    <strong>{student.displayName}</strong>
                                                    <small>{[student.username, student.grade && `Khối ${student.grade}`, student.className].filter(Boolean).join(' · ')}</small>
                                                </div>
                                                <div className="admin-class-actions">
                                                    <button aria-label={`Sửa hồ sơ ${student.displayName}`} className="ghost-button" disabled={busy}
                                                        onClick={() => setStudentForm(student)} type="button">Sửa hồ sơ</button>
                                                    <button aria-label={`Bỏ ${student.displayName} khỏi lớp`} className="ghost-button admin-class-danger" disabled={busy}
                                                        onClick={() => runAction(`/${classId}/students/${student.id}/membership`, 'DELETE', null,
                                                            'Đã bỏ học sinh khỏi lớp.', () => setStudentForm(null))} type="button">Bỏ khỏi lớp</button>
                                                </div>
                                            </li>
                                        ))}
                                    </ul>
                                )}
                            </>
                        ) : data.classes.length > 0 && <p>Chọn một lớp để xem danh sách học sinh.</p>}
                    </div>
                </div>
            )}
        </>
    )
}
