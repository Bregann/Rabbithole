/**
 * The spring for things settling back into place (swipes letting go, sheets opening): quick, and critically damped
 * with overshoot clamped, so it eases in without bouncing past the end
 */
export const SETTLE_SPRING = { damping: 32, stiffness: 260, overshootClamping: true }
