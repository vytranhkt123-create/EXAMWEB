import { useEffect, useRef, useState } from 'react'
import { api } from '../services/api'
import { formatDateTime } from '../utils/datetime'
import { MathText } from './MathText'
import { QuestionContent } from './QuestionContent'

const scoreFormat = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 })

export function AttemptReviewDialog({ attempt, onClose }) {
    const dialogRef = useRef(null)
    const [detail, setDetail] = useState(null)
    const [error, setError] = useState('')
    const [showAll, setShowAll] = useState(false)
    const { id, testId } = attempt

    useEffect(() => {
        dialogRef.current.showModal()
        const controller = new AbortController()

        api(`/${encodeURIComponent(testId)}/attempts/${encodeURIComponent(id)}`, { signal: controller.signal })
            .then((data) => {
                if (!controller.signal.aborted) setDetail(data)
            })
            .catch((err) => {
                if (!controller.signal.aborted) setError(err.message)
            })

        return () => controller.abort()
    }, [id, testId])

    const results = detail?.results
    const needsReview = results?.filter((item) => !item.isCorrect).length ?? 0

    return (
        <dialog aria-labelledby="attempt-review-title" className="modal-card attempt-review" onClose={onClose} ref={dialogRef}>
            <header className="attempt-review-header">
                <div>
                    <h2 id="attempt-review-title">Bài làm của {attempt.studentName}</h2>
                    <p>{formatDateTime(attempt.submittedAt)} · {scoreFormat.format(attempt.score)}/{scoreFormat.format(attempt.scoreTotal)} điểm</p>
                </div>
                <form method="dialog">
                    <button className="ghost-button" type="submit">Đóng</button>
                </form>
            </header>

            {error && <p role="alert">Không tải được bài làm. {error}</p>}
            {!detail && !error && <p role="status">Đang tải bài làm…</p>}
            {detail && results === null && <p>Lượt nộp này chỉ lưu điểm và số câu đúng. Chi tiết từng câu được lưu từ các lượt nộp mới.</p>}
            {results?.length === 0 && <p>Bài làm này không có câu hỏi.</p>}
            {needsReview > 0 && (
                <div className="attempt-review-filters" aria-label="Lọc câu hỏi" role="group">
                    <button aria-pressed={!showAll} className="ghost-button" onClick={() => setShowAll(false)} type="button">
                        Sai hoặc bỏ trống ({needsReview})
                    </button>
                    <button aria-pressed={showAll} className="ghost-button" onClick={() => setShowAll(true)} type="button">
                        Tất cả ({results.length})
                    </button>
                </div>
            )}
            {results?.map((item, index) => {
                if (!showAll && needsReview > 0 && item.isCorrect) return null

                return (
                    <article className="attempt-review-question" key={index}>
                        <div className="attempt-review-question-header">
                            <h3>Câu {index + 1}</h3>
                            <span className={item.isCorrect ? 'status-chip' : item.isAnswered ? 'status-chip danger' : 'status-chip warning'}>
                                {item.isCorrect ? 'Đúng' : item.isAnswered ? 'Sai' : 'Bỏ trống'}
                            </span>
                            <span>{scoreFormat.format(item.scoreEarned)}/{scoreFormat.format(item.scorePossible)} điểm</span>
                        </div>
                        <QuestionContent imageUrl={item.questionImageUrl} text={item.questionContent} />
                        <dl className="attempt-review-answers">
                            <div>
                                <dt>Học sinh trả lời</dt>
                                <dd>
                                    {item.selectedAnswers.length > 0 ? (
                                        <ul>{item.selectedAnswers.map((answer, answerIndex) => <li key={answerIndex}><MathText text={answer} /></li>)}</ul>
                                    ) : item.isAnswered ? 'Không tìm thấy lựa chọn trong đề lúc chấm' : 'Chưa trả lời'}
                                </dd>
                            </div>
                            <div>
                                <dt>Đáp án đúng</dt>
                                <dd><ul>{item.correctAnswers.map((answer, answerIndex) => <li key={answerIndex}><MathText text={answer} /></li>)}</ul></dd>
                            </div>
                        </dl>
                    </article>
                )
            })}
        </dialog>
    )
}
