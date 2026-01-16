import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface CreatePaymentIntentResponse {
  clientSecret: string;
  paymentIntentId: string;
  publishableKey: string;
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

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private apiUrl = 'http://localhost:8000/Payment';

  constructor(private http: HttpClient) { }

  createPaymentIntent(amount: number, apartmentId: number): Observable<CreatePaymentIntentResponse> {
    return this.http.post<CreatePaymentIntentResponse>(`${this.apiUrl}/CreatePaymentIntent`, {
      amount: amount,
      apartmentId: apartmentId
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
}

