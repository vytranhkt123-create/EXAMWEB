export function formatRoleLabel(role) {
    if (role === 'Admin') return 'Quản trị hệ thống'
    if (role === 'Teacher') return 'Giáo viên'
    if (role === 'User') return 'Học sinh'
    return role || 'Học sinh'
}
