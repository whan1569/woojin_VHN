#ifndef MOCK_PLCTYPES_H
#define MOCK_PLCTYPES_H
#include <stdint.h>
typedef uint8_t BOOL;
typedef uint8_t USINT;
typedef uint16_t UINT;
/* Host pointer-width for mock ONLY, not a B&R ABI declaration. */
typedef uintptr_t UDINT;
#endif
