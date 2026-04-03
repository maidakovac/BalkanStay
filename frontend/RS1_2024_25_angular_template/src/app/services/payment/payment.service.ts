import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface CreatePaymentIntentResponse {
  clientSecret: string;
  paymentIntentId: string;
  publishableKey: string;
  checkoutSessionId: string;
  amount: number;
  currency: string;
  nights: number;
  pricePerNight: number;
}

export interface ConfirmPaymentResponse {
  status: string;
  paymentIntentId: string;
}

export interface PaymentStatusResponse {
  status: string;
  paymentIntentId: string;
  amount: number;
  currency: string;
}

export interface CheckoutStatusResponse {
  checkoutSessionId: string;
  status: string;
  amount: number;
  currency: string;
  nights: number;
  pricePerNight: number;
  reservationId?: number | null;
  apartmentName?: string | null;
  startDate: string;
  endDate: string;
  lastError?: string | null;
}

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private apiUrl = 'http://localhost:8000/Payment';

  constructor(private http: HttpClient) { }

  createPaymentIntent(apartmentId: number, startDate: string, endDate: string): Observable<CreatePaymentIntentResponse> {
    return this.http.post<CreatePaymentIntentResponse>(`${this.apiUrl}/CreatePaymentIntent`, {
      apartmentId: apartmentId,
      startDate: startDate,
      endDate: endDate
    });
  }

  confirmPayment(paymentIntentId: string, paymentMethodId: string): Observable<ConfirmPaymentResponse> {
    return this.http.post<ConfirmPaymentResponse>(`${this.apiUrl}/ConfirmPayment`, {
      paymentIntentId: paymentIntentId,
      paymentMethodId: paymentMethodId
    });
  }

  getPaymentStatus(paymentIntentId: string): Observable<PaymentStatusResponse> {
    return this.http.get<PaymentStatusResponse>(`${this.apiUrl}/GetPaymentStatus/${paymentIntentId}`);
  }

  getCheckoutStatus(checkoutSessionId: string): Observable<CheckoutStatusResponse> {
    return this.http.get<CheckoutStatusResponse>(`${this.apiUrl}/GetCheckoutStatus/${checkoutSessionId}`);
  }
}
