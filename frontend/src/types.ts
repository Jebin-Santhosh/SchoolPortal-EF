export type Role = 'Admin' | 'Teacher' | 'Student'

export interface AuthUser {
  userId: number
  fullName: string
  designation: Role
}

export interface TokenResponse {
  accessToken: string
  expiresAt: string
  user: AuthUser
}

export interface RegisterRequest {
  fullName: string
  dateOfBirth: string
  designation: 'Teacher' | 'Student'
  email: string
  password: string
}

export interface Mark {
  markId: number
  studentId: number
  studentName: string
  subjectId: number
  subjectName: string
  score: number
  enteredBy: number
  updatedAt: string
}

export interface MarkForm {
  studentId: number
  subjectId: number
  score: number
}

export interface Subject {
  subjectId: number
  subjectName: string
}

export interface StudentOption {
  userId: number
  fullName: string
}

export interface PendingTeacher {
  userId: number
  fullName: string
  email: string
  dateOfBirth: string
  createdAt: string
}
