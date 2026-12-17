export function toggleChoice(ids, id) {
    return ids.includes(id) ? ids.filter((choice) => choice !== id) : [...ids, id]
}

export function hasAnswerValue(value) {
    return Array.isArray(value) ? value.length > 0 : Boolean(value?.trim())
}
