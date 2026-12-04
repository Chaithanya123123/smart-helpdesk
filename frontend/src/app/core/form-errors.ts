import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';
import { ProblemDetails } from './models';

/**
 * Copies field errors from a 400 ProblemDetails response onto the matching form controls,
 * so server-side validation shows up next to the right input.
 * Returns a general message for errors that do not match a control.
 */
export function applyServerErrors(form: FormGroup, error: unknown): string | null {
  if (!(error instanceof HttpErrorResponse)) return 'Something went wrong.';
  const problem = error.error as ProblemDetails | null;
  if (error.status !== 400 || !problem?.errors) {
    return problem?.detail ?? problem?.title ?? 'Something went wrong.';
  }

  const unmatched: string[] = [];
  for (const [field, messages] of Object.entries(problem.errors)) {
    const control = form.get(field);
    if (control) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }
  return unmatched.length ? unmatched.join(' ') : null;
}
