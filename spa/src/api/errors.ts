import type { ProblemDetails, ValidationProblemDetails } from './generated/models';

/** Turns an API error into a message for the user, listing validation errors when present. */
export function errorMessage(error: unknown): string {
  const problem = error as ValidationProblemDetails | ProblemDetails | null | undefined;
  if (problem && 'errors' in problem && problem.errors) {
    return Object.values(problem.errors).flat().join(' ');
  }

  return problem?.detail ?? problem?.title ?? 'Something went wrong. Please try again.';
}
