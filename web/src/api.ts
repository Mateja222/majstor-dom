export type Role = 'Client' | 'Craftsman' | 'Admin'
export type Status = 'Pending' | 'InDiscussion' | 'Approved' | 'Rejected' | 'Cancelled' | 'Completed'
export type Unit = 'SquareMeter' | 'Meter' | 'Piece'
export type Day = 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday' | 'Sunday'

export interface User { id: number; email: string; fullName: string; phone: string; role: Role; craftsmanId: number | null }
export interface AuthResult { token: string; expiresAtUtc: string; user: User }
export interface Profession { id: number; name: string; craftsmenCount: number }
export interface City { name: string; craftsmenCount: number }
export interface Photo { id: number; url: string; caption: string | null }
export interface CraftsmanListItem { id: number; fullName: string; profession: string; city: string; yearsOfExperience: number
  bio: string | null; avatarUrl: string | null; services: string[]
  cities: string[]; rating: number | null; reviewCount: number; isVerified: boolean }
export interface CityOption { id: number; name: string }
export interface Review { rating: number; comment: string | null; createdAtUtc: string; reply: string | null }
export interface PublicReview extends Review { id: number; author: string; serviceName: string }
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number }
export interface Service { id: number; name: string; description: string | null; durationMinutes: number; priceFrom: number | null
  unit: Unit | null; pricePerUnit: number | null; minutesPerUnit: number | null; quantityHint: string | null; canSplit: boolean }
export interface Segment { startsAt: string; endsAt: string }
export interface Plan { durationMinutes: number; estimatedPrice: number | null; endsAt: string; segments: Segment[] }
export interface WorkingHours { day: Day; start: string; end: string }
export interface Craftsman {
  id: number; fullName: string; professionId: number; profession: string; city: string; bio: string | null
  yearsOfExperience: number; isActive: boolean; isVerified: boolean; services: Service[]; workingHours: WorkingHours[]
  serviceArea: string | null; warranty: string | null; avatarUrl: string | null
  memberSinceUtc: string; completedJobs: number; photos: Photo[]
  cities: CityOption[]; rating: number | null; ratingCounts: number[]
}
export interface Availability { serviceId: number; durationMinutes: number; estimatedPrice: number | null; days: { date: string; startTimes: string[] }[] }
export interface TimeOff { id: number; startsAt: string; endsAt: string; reason: string | null }
export interface BookingRequest {
  id: number; status: Status; statusReason: string | null
  craftsmanId: number; craftsmanName: string; craftsmanPhone: string | null
  clientId: number; clientName: string; clientPhone: string | null
  serviceId: number | null; serviceName: string; isCustom: boolean; startsAt: string; endsAt: string
  proposedStartsAt: string | null; proposedEndsAt: string | null; proposedPrice: number | null
  quantity: number | null; unit: Unit | null; estimatedPrice: number | null; isPriceAgreed: boolean; durationMinutes: number
  segments: Segment[]; proposedSegments: Segment[]
  review: Review | null; isReviewRemoved: boolean; photoIds: number[]
  address: string; description: string; createdAtUtc: string; unreadMessages: number
}
export interface Message { id: number; senderId: number; senderName: string; text: string; sentAtUtc: string; readAtUtc: string | null }
export interface Calendar { workingHours: WorkingHours[]; timeOffs: TimeOff[]; requests: BookingRequest[]; drives: Drive[]; routes: DayRoute[] }
export interface Place { id: number; label: string; isApproximate: boolean }
export interface Drive { fromRequestId: number; toRequestId: number; startsAt: string; minutes: number; km: number }
export interface DayRoute { date: string; stops: number; minutes: number; km: number; mapUrl: string }
export interface Neighbour { requestId: number; serviceName: string; address: string; at: string; minutes: number | null; km: number | null }
export interface RequestTravel { place: Place | null; baseMinutes: number | null; baseKm: number | null; previous: Neighbour | null; next: Neighbour | null; mapUrl: string }
export interface TravelSettings { baseAddress: string | null; baseCity: string; basePlace: Place | null; maxDistanceKm: number | null; bufferMinutes: number }

export interface AdminSummary { clients: number; craftsmen: number; blocked: number; openRequests: number; approvedRequests: number
  completedRequests: number; reviews: number; reportedReviews: number }
export interface AdminUser { id: number; fullName: string; email: string; phone: string; role: Role; createdAtUtc: string
  blockedAtUtc: string | null; blockReason: string | null
  craftsmanId: number | null; profession: string | null; city: string | null; isVerified: boolean; requestCount: number }
export interface AdminReview { id: number; craftsmanId: number; craftsmanName: string; clientName: string; serviceName: string
  rating: number; comment: string | null; reply: string | null; createdAtUtc: string
  reports: { userName: string; reason: string; createdAtUtc: string }[] }

export class ApiError extends Error {
  constructor(public status: number, message: string, public code?: string) { super(message) }
}

const fieldNames: Record<string, string> = {
  Email: 'email', Password: 'lozinka', FullName: 'ime i prezime', Phone: 'telefon', City: 'grad', Bio: 'opis',
  YearsOfExperience: 'godine iskustva', Name: 'naziv', DurationMinutes: 'trajanje', PriceFrom: 'cena',
  Address: 'adresa', Description: 'opis', Text: 'poruka', Reason: 'razlog', StartsAt: 'početak', EndsAt: 'kraj',
  ServiceArea: 'gde radite', Warranty: 'garancija', Caption: 'opis slike', PricePerUnit: 'cena po jedinici', MinutesPerUnit: 'vreme po jedinici', Quantity: 'količina', Title: 'naziv posla', PreferredDate: 'željeni dan', Price: 'cena', Rating: 'ocena', Comment: 'utisak', BaseAddress: 'polazna adresa', MaxDistanceKm: 'najveća daljina', BufferMinutes: 'dodatno vreme',
}

function errorText(status: number, body: any): string {
  if (body?.detail) return body.detail
  if (body?.errors) {
    const lines = Object.entries(body.errors as Record<string, string[]>).map(([key, messages]) => {
      // API ima svoje poruke na srpskom; podrazumevane poruke okvira su na engleskom, pa ih zamenjujemo.
      const own = messages.find(m => !/^The /.test(m) && !key.startsWith('$'))
      return own ?? `Proverite polje „${fieldNames[key] ?? key.replace('$.', '')}”.`
    })
    return lines.join(' ')
  }
  if (status === 413) return 'Slika je prevelika. Najviše 8 MB.'
  if (status === 429) return 'Previše pokušaja. Sačekajte minut, pa pokušajte ponovo.'
  if (status === 403) return 'Nemate pristup ovoj stranici.'
  return 'Server nije uspeo da obradi zahtev. Pokušajte ponovo.'
}

let token: string | null = null
let onUnauthorized = () => {}
export function configureApi(newToken: string | null, unauthorized: () => void) {
  token = newToken
  onUnauthorized = unauthorized
}

async function call<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch('/api' + path, {
      method,
      headers: {
        ...(body !== undefined && !(body instanceof FormData) && { 'Content-Type': 'application/json' }),
        ...(token && { Authorization: `Bearer ${token}` }),
      },
      body: body === undefined || body instanceof FormData ? body : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'Nema veze sa serverom. Proverite internet i pokušajte ponovo.')
  }
  const text = await response.text()
  let data: any = null
  try { data = text ? JSON.parse(text) : null } catch { /* odgovor nije JSON, npr. greška proxy-ja */ }
  if (!response.ok) {
    if (response.status === 401 && token) onUnauthorized()
    throw new ApiError(response.status, errorText(response.status, data), data?.code ?? undefined)
  }
  return data as T
}

/** Slika uz zahtev traži prijavu, pa ne može direktno u <img src>. */
export async function getImage(path: string): Promise<string> {
  const response = await fetch('/api' + path, { headers: token ? { Authorization: `Bearer ${token}` } : {} })
  if (!response.ok) throw new ApiError(response.status, 'Slika nije mogla da se učita.')
  return URL.createObjectURL(await response.blob())
}

export const api = {
  get: <T,>(path: string) => call<T>('GET', path),
  post: <T,>(path: string, body?: unknown) => call<T>('POST', path, body),
  put: <T,>(path: string, body: unknown) => call<T>('PUT', path, body),
  delete: (path: string) => call<null>('DELETE', path),
}
