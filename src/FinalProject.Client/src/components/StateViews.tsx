interface MessageProps {
  message: string
}

export function LoadingState({ message = 'Loading...' }: Partial<MessageProps>) {
  return (
    <p className="state" role="status">
      {message}
    </p>
  )
}

export function EmptyState({ message }: MessageProps) {
  return <p className="state">{message}</p>
}

interface ErrorStateProps extends MessageProps {
  onRetry?: () => void
}

export function ErrorState({ message, onRetry }: ErrorStateProps) {
  return (
    <div className="state state--error" role="alert">
      <p>{message}</p>
      {onRetry && (
        <button type="button" onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  )
}
