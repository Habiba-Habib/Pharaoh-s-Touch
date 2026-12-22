
import cv2

# Open the laptop webcam
cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)

if not cap.isOpened():
    print("ERROR: Could not open webcam")
    exit()

while True:
    success, frame = cap.read()

    if not success:
        print("ERROR: Could not read camera frame")
        break

    # Mirror the camera image
    frame = cv2.flip(frame, 1)

    # Display the camera
    cv2.imshow("AR Museum - Camera Test", frame)

    # Press Q to exit
    if cv2.waitKey(1) & 0xFF == ord("q"):
        break

cap.release()
cv2.destroyAllWindows()
