import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { expect, fn } from 'storybook/test'
import LoginForm from './LoginForm'

const meta = {
  component: LoginForm,
  args: { error: null, submitting: false, onSubmit: fn() },
} satisfies Meta<typeof LoginForm>

export default meta
type Story = StoryObj<typeof meta>

/** Sign in stays off until both fields are filled */
export const Empty: Story = {
  play: async ({ args, canvas, userEvent }) => {
    const signIn = canvas.getByRole('button', { name: 'Sign in' })
    await expect(signIn).toHaveAttribute('aria-disabled', 'true')

    await userEvent.type(canvas.getByLabelText('Username'), 'ben')
    await expect(signIn).toHaveAttribute('aria-disabled', 'true')

    await userEvent.type(canvas.getByLabelText('Password'), 'hunter2')
    await userEvent.click(signIn)
    await expect(args.onSubmit).toHaveBeenCalledWith('ben', 'hunter2')
  },
}

export const WrongPassword: Story = { args: { error: 'Wrong username or password' } }

export const SigningIn: Story = { args: { submitting: true } }
