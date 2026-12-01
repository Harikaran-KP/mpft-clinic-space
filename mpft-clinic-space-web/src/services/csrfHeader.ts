// The API refuses any call that changes data unless it carries this header (protection against
// cross-site request forgery). A page on another site cannot add it. Every POST sends it.
export const csrfHeader = { 'X-Requested-With': 'XMLHttpRequest' }
