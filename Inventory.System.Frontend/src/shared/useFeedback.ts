import { App } from 'antd'
import { errorText } from './format'

// Runs an action and shows a success or error message. Async actions (API calls) are awaited before either message.
export function useFeedback() {
  const { message } = App.useApp()

  function feedback(action: () => Promise<unknown>, success?: string): Promise<boolean>
  function feedback(action: () => void, success?: string): boolean
  function feedback(action: () => unknown, success?: string): boolean | Promise<boolean> {
    const done = () => { if (success) void message.success(success); return true }
    const failed = (error: unknown) => { void message.error(errorText(error)); return false }
    try {
      const result = action()
      return result instanceof Promise ? result.then(done, failed) : done()
    } catch (error) { return failed(error) }
  }

  return feedback
}
