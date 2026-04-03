import { Component, Input, OnInit, OnDestroy, AfterViewInit, ViewChild, ElementRef } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators, FormsModule } from '@angular/forms';
import { ReservationService } from '../../services/reservation/reservation.service';
import { Reservation } from '../../models/reservation.model';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MyAuthService } from '../../services/auth-services/my-auth.service';
import {NgClass} from '@angular/common';
import { CommonModule } from '@angular/common';
import { PaymentService } from '../../services/payment/payment.service';
import { loadStripe, Stripe, StripeElements, StripeCardElement } from '@stripe/stripe-js';
import { firstValueFrom } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { throwError } from 'rxjs';


@Component({
  selector: 'app-reservation-box',
  templateUrl: './reservation-box.component.html',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatFormFieldModule,
    MatInputModule,
    NgClass,
  ],
  styleUrls: ['./reservation-box.component.css']
})
export class ReservationBoxComponent implements OnInit, AfterViewInit, OnDestroy {
  @Input() apartmentId!: number;
  @Input() pricePerNight: number = 0;
  @ViewChild('cardElement') cardElementRef!: ElementRef;
  
  reservationForm: FormGroup;
  occupiedDates: Date[] = [];
  minDate: Date = new Date();
  maxCheckOutDate: Date | null = null;
  minCheckOutDate: Date | null = null;
  message: string | null = null;
  messageType: 'error' | 'success' | null = null;
  confirmMode: boolean = false;
  pendingStartDate: Date | null = null;
  pendingEndDate: Date | null = null;
  modalStep: 1 | 2 = 1;
  paymentMethod: 'cash' | 'card' = 'cash';

  stripe: Stripe | null = null;
  elements: StripeElements | null = null;
  cardElement: StripeCardElement | null = null;
  paymentIntentClientSecret: string | null = null;
  paymentIntentId: string | null = null;
  checkoutSessionId: string | null = null;
  publishableKey: string | null = null;
  showPaymentForm: boolean = false;
  isProcessingPayment: boolean = false;
  paymentError: string | null = null;
  checkoutAmount: number | null = null;
  checkoutStatusPoller: ReturnType<typeof setInterval> | null = null;


  constructor(
    private fb: FormBuilder,
    private reservationService: ReservationService,
    private authService: MyAuthService,
    private paymentService: PaymentService
  ) {
    this.reservationForm = this.fb.group({
      startDate: ['', Validators.required],
      endDate: ['', Validators.required]
    });
  }

  ngOnInit() {
    if (this.apartmentId) {
      this.loadOccupiedDates();
    }
  }

  async ngAfterViewInit() {
    
  }

  ngOnDestroy() {
    this.stopCheckoutPolling();
    if (this.cardElement) {
      this.cardElement.destroy();
    }
  }

  calculateNights(): number {
    if (!this.pendingStartDate || !this.pendingEndDate) {
      return 0;
    }
    const start = new Date(this.pendingStartDate);
    const end = new Date(this.pendingEndDate);
    return Math.ceil((end.getTime() - start.getTime()) / (1000 * 3600 * 24));
  }

  calculateTotalPrice(): number {
    if (!this.pendingStartDate || !this.pendingEndDate || this.pricePerNight <= 0) {
      return 0;
    }
    const nights = this.calculateNights();
    return nights * this.pricePerNight;
  }

  async initializeStripe() {
    if (this.stripe) {
      return;
    }

    try {
      
      const startDate = this.pendingStartDate?.toISOString();
      const endDate = this.pendingEndDate?.toISOString();
      if (!startDate || !endDate) {
        this.paymentError = 'Invalid reservation dates.';
        return;
      }

      console.log('Creating payment intent for:', { apartmentId: this.apartmentId, startDate, endDate });

      const response = await firstValueFrom(
        this.paymentService.createPaymentIntent(this.apartmentId, startDate, endDate).pipe(
          catchError(error => {
            console.error('Payment intent creation error:', error);
            const errorMessage = error.error?.error || error.message || 'Failed to create payment intent';
            return throwError(() => ({ ...error, message: errorMessage }));
          })
        )
      );
      
      if (!response) {
        this.paymentError = 'Failed to initialize payment.';
        return;
      }

      this.paymentIntentClientSecret = response.clientSecret;
      this.paymentIntentId = response.paymentIntentId;
      this.checkoutSessionId = response.checkoutSessionId;
      this.publishableKey = response.publishableKey;
      this.checkoutAmount = response.amount;

      if (!this.publishableKey) {
        this.paymentError = 'Publishable key not available.';
        return;
      }

      
      this.stripe = await loadStripe(this.publishableKey);
      
      if (!this.stripe || !this.paymentIntentClientSecret) {
        this.paymentError = 'Failed to load Stripe.';
        return;
      }

      
      this.elements = this.stripe.elements({
        clientSecret: this.paymentIntentClientSecret,
      });

      
      this.cardElement = this.elements.create('card', {
        style: {
          base: {
            fontSize: '16px',
            color: '#32325d',
            '::placeholder': {
              color: '#aab7c4',
            },
          },
          invalid: {
            color: '#fa755a',
          },
        },
      });

      
      if (this.cardElementRef?.nativeElement) {
        this.cardElement.mount(this.cardElementRef.nativeElement);
      }

      
      this.cardElement.on('change', (event) => {
        if (event.error) {
          this.paymentError = event.error.message;
        } else {
          this.paymentError = null;
        }
      });
    } catch (error: any) {
      console.error('Error initializing Stripe:', error);
      
      
      let errorMessage = 'Failed to initialize payment.';
      if (error.error) {
        errorMessage = error.error.error || error.error.message || errorMessage;
      } else if (error.message) {
        errorMessage = error.message;
      }
      
      this.paymentError = errorMessage;
    }
  }

  private normalizeDate(date: Date): Date {
    return new Date(Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()));
  }

  startDateFilter = (date: Date | null): boolean => {
    if (!date) return false;
    const normalizedDate = this.normalizeDate(date);


    const isLastDayOfReservation = this.occupiedDates.some((d, index, array) => {
      const nextDay = new Date(d);
      nextDay.setDate(nextDay.getDate() + 1);
      return (
        d.getTime() === normalizedDate.getTime() &&
        !array.some(occupiedDate => occupiedDate.getTime() === nextDay.getTime())
      );
    });

    return (
      !this.occupiedDates.some(d => d.getTime() === normalizedDate.getTime()) ||
      isLastDayOfReservation
    );
  };

  endDateFilter = (date: Date | null): boolean => {
    if (!date || !this.reservationForm.controls['startDate'].value) return false;
    const normalizedDate = this.normalizeDate(date);

    console.log("Proverava End Date:", normalizedDate);

    const isFirstDayOfReservation = this.occupiedDates.some((d, index, array) => {
      const previousDay = new Date(d);
      previousDay.setDate(previousDay.getDate() - 1);
      return (
        d.getTime() === normalizedDate.getTime() &&
        !array.some(occupiedDate => occupiedDate.getTime() === previousDay.getTime())
      );
    });

    return (
      !this.occupiedDates.some(d => d.getTime() === normalizedDate.getTime()) ||
      isFirstDayOfReservation
    );
  };

  loadOccupiedDates() {
    this.reservationService.getOccupiedDates(this.apartmentId).subscribe(dates => {
      let blockedDates: Date[] = [];
      dates.forEach(d => {
        let start = this.normalizeDate(new Date(d.startDate));
        let end = this.normalizeDate(new Date(d.endDate));
        let currentDate = new Date(start);
        while (currentDate <= end) {
          blockedDates.push(this.normalizeDate(new Date(currentDate)));
          currentDate.setDate(currentDate.getDate() + 1);
        }
      });
      this.occupiedDates = blockedDates;
    });
  }

  onStartDateChange(selectedDate: Date | null) {
    if (!selectedDate) return;

    const normalizedStart = this.normalizeDate(selectedDate);

    this.minCheckOutDate = normalizedStart;

    const firstOccupied = this.occupiedDates
      .filter(d => d > normalizedStart)
      .sort((a, b) => a.getTime() - b.getTime())[0];

    this.maxCheckOutDate = firstOccupied ?? null;

    if (this.reservationForm.controls['endDate'].value &&
      new Date(this.reservationForm.controls['endDate'].value) < normalizedStart) {
      this.reservationForm.controls['endDate'].setValue(null);
    }
  }
  cancelConfirmation() {
    this.confirmMode = false;
    this.modalStep = 1;
    this.paymentMethod = 'cash';
    this.showPaymentForm = false;
    this.pendingStartDate = null;
    this.pendingEndDate = null;
    this.reservationForm.reset();
    this.minCheckOutDate = null;
    this.maxCheckOutDate = null;
    this.paymentError = null;
    this.paymentIntentClientSecret = null;
    this.paymentIntentId = null;
    this.checkoutSessionId = null;
    this.checkoutAmount = null;
    this.stripe = null;
    this.stopCheckoutPolling();
    if (this.cardElement) {
      this.cardElement.unmount();
      this.cardElement = null;
    }
    this.elements = null;
  }

  modalNextStep() {
    this.modalStep = 2;
    this.paymentMethod = 'cash';
    this.showPaymentForm = false;
    this.paymentError = null;
  }

  modalBackStep() {
    this.modalStep = 1;
    this.paymentMethod = 'cash';
    this.showPaymentForm = false;
    this.paymentError = null;
    this.paymentIntentClientSecret = null;
    this.paymentIntentId = null;
    this.checkoutSessionId = null;
    this.checkoutAmount = null;
    this.stripe = null;
    this.stopCheckoutPolling();
    if (this.cardElement) {
      this.cardElement.unmount();
      this.cardElement = null;
    }
    this.elements = null;
  }

  setPaymentMethod(method: 'cash' | 'card') {
    this.paymentMethod = method;
    this.paymentError = null;
    if (method === 'card') {
      this.showPaymentForm = true;
      setTimeout(() => this.initializeStripe(), 200);
    } else {
      this.showPaymentForm = false;
      if (this.cardElement) {
        this.cardElement.unmount();
        this.cardElement = null;
      }
      this.elements = null;
    }
  }

  togglePaymentForm() {
    this.showPaymentForm = !this.showPaymentForm;
    this.paymentMethod = this.showPaymentForm ? 'card' : 'cash';
    this.paymentError = null;
    if (this.showPaymentForm) {
      setTimeout(() => this.initializeStripe(), 100);
    } else {
      if (this.cardElement) {
        this.cardElement.unmount();
        this.cardElement = null;
      }
      this.elements = null;
    }
  }

  async processPayment() {
    if (!this.stripe || !this.cardElement || !this.paymentIntentClientSecret) {
      this.paymentError = 'Payment not initialized.';
      return;
    }

    this.isProcessingPayment = true;
    this.paymentError = null;

    try {
      
      const { error, paymentIntent } = await this.stripe.confirmCardPayment(
        this.paymentIntentClientSecret,
        {
          payment_method: {
            card: this.cardElement,
          },
        }
      );

      if (error) {
        this.paymentError = error.message || 'Payment failed.';
        this.isProcessingPayment = false;
        return;
      }

      if (paymentIntent && paymentIntent.status === 'succeeded') {
        this.startCheckoutPolling();
      } else if (paymentIntent && paymentIntent.status === 'processing') {
        this.startCheckoutPolling();
      } else {
        this.paymentError = 'Payment was not completed.';
        this.isProcessingPayment = false;
      }
    } catch (error: any) {
      console.error('Payment error:', error);
      this.paymentError = error.message || 'An error occurred during payment.';
      this.isProcessingPayment = false;
    }
  }

  confirmReservation() {
    if (this.paymentMethod === 'card' && this.showPaymentForm) {
      this.processPayment();
      return;
    }

  
    const loggedInUser = this.authService.getMyAuthInfo();
    if (!loggedInUser || !this.pendingStartDate || !this.pendingEndDate) {
      this.message = 'Something went wrong.';
      this.messageType = 'error';
      return;
    }
    
    const reservation: Reservation = {
      reservationID: 0,
      accountID: loggedInUser.userId,
      apartmentId: this.apartmentId,
      startDate: this.pendingStartDate.toISOString(),
      endDate: this.pendingEndDate.toISOString(),
      status: true
    };

    this.reservationService.createReservation(reservation).subscribe({
      next: () => {
        this.message = 'Reservation successful! Find it on your profile.';
        this.messageType = 'success';
        this.reservationForm.reset();
        this.confirmMode = false;
        this.modalStep = 1;
        this.paymentMethod = 'cash';
        this.pendingStartDate = null;
        this.pendingEndDate = null;
        this.minCheckOutDate = null;
        this.maxCheckOutDate = null;

        setTimeout(() => {
        this.message = null;
        this.messageType = null;
      }, 5000);
      },
      error: (error) => {
        console.error('Reservation error:', error);
        this.message = 'Reservation failed. Please try again.';
        this.messageType = 'error';
        
        setTimeout(() => {
          this.message = null;
          this.messageType = null;
        }, 5000);
      }
    });
  }

  submitReservation() {
    this.message = null;
    this.messageType = null;

    if (this.reservationForm.valid) {
      const startDate = this.normalizeDate(this.reservationForm.value.startDate);
      const endDate = this.normalizeDate(this.reservationForm.value.endDate);

      const loggedInUser = this.authService.getMyAuthInfo();
      if (!loggedInUser) {
        this.message = 'You must be logged in to make a reservation.';
        this.messageType = 'error';
        return;
      }

      this.confirmMode = true;
      this.modalStep = 1;
      this.paymentMethod = 'cash';
      this.showPaymentForm = false;
      this.pendingStartDate = startDate;
      this.pendingEndDate = endDate;
    }
  }

  private startCheckoutPolling() {
    if (!this.checkoutSessionId) {
      this.paymentError = 'Checkout session not found.';
      this.isProcessingPayment = false;
      return;
    }

    this.message = 'Payment received. Finalizing reservation...';
    this.messageType = 'success';

    this.stopCheckoutPolling();
    this.checkoutStatusPoller = setInterval(() => {
      if (!this.checkoutSessionId) {
        this.stopCheckoutPolling();
        return;
      }

      this.paymentService.getCheckoutStatus(this.checkoutSessionId).subscribe({
        next: (status) => {
          if (status.status === 'reservation_created') {
            this.handleSuccessfulPaidReservation();
            return;
          }

          if (status.status === 'reservation_failed' || status.status === 'refunded' || status.status === 'payment_failed' || status.status === 'cancelled') {
            this.handleFailedPaidReservation(status.lastError || 'Payment could not be matched to a reservation.');
          }
        },
        error: (error) => {
          console.error('Checkout status error:', error);
        }
      });
    }, 2500);
  }

  private stopCheckoutPolling() {
    if (this.checkoutStatusPoller) {
      clearInterval(this.checkoutStatusPoller);
      this.checkoutStatusPoller = null;
    }
  }

  private handleSuccessfulPaidReservation() {
    this.stopCheckoutPolling();
    this.message = 'Reservation successful! Payment processed and reservation confirmed. Find it on your profile.';
    this.messageType = 'success';
    this.reservationForm.reset();
    this.confirmMode = false;
    this.modalStep = 1;
    this.paymentMethod = 'cash';
    this.showPaymentForm = false;
    this.pendingStartDate = null;
    this.pendingEndDate = null;
    this.minCheckOutDate = null;
    this.maxCheckOutDate = null;
    this.isProcessingPayment = false;
    this.paymentError = null;
    this.checkoutAmount = null;

    if (this.cardElement) {
      this.cardElement.unmount();
      this.cardElement = null;
    }

    this.elements = null;
    this.paymentIntentClientSecret = null;
    this.paymentIntentId = null;
    this.checkoutSessionId = null;
    this.loadOccupiedDates();

    setTimeout(() => {
      this.message = null;
      this.messageType = null;
    }, 25000);
  }

  private handleFailedPaidReservation(errorMessage: string) {
    this.stopCheckoutPolling();
    this.message = errorMessage.includes('refund')
      ? errorMessage
      : `${errorMessage} If payment was captured, the backend will refund it automatically.`;
    this.messageType = 'error';
    this.isProcessingPayment = false;
    this.paymentError = errorMessage;
  }



}
