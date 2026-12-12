# Code Generation Flow

This document details the end-to-end execution flow for generating a Steam Guard authentication code.

## Flow Summary

**Trigger:** Caller invokes `ISteamGuard.GenerateAuthenticationCode(string totpKey)`
**Result:** Returns 5-character Steam Guard code
**Duration:** < 1ms typical
**Side effects:** None

## Sequence Diagram

```mermaid
sequenceDiagram
    autonumber
    participant Caller as Consuming Application
    participant SG as SteamGuard
    participant TSP as ITimeStepProvider
    participant DT as DateTimeExtensions
    participant HMAC as HMACSHA1

    Caller->>SG: GenerateAuthenticationCode("JBSWY3DPEHPK3PXP")

    Note over SG: Step 1: Base32 Decode
    SG->>SG: EncodeToBase32(totpKey)
    SG-->>SG: byte[10] securityToken

    Note over SG: Step 2: Get Time Step
    SG->>TSP: GetCurrentTimeStep()
    TSP->>DT: GetElapsedUnixTime(DateTime.UtcNow)
    DT-->>TSP: TimeSpan since epoch
    TSP->>TSP: ticks / 30s interval
    TSP-->>SG: long timeStep (e.g., 1234567)

    Note over SG: Step 3: HMAC-SHA1 + Truncation
    SG->>SG: BitConverter.GetBytes(HostToNetworkOrder(timeStep))
    SG->>HMAC: ComputeHash(timeStepBytes)
    HMAC-->>SG: byte[20] hmac
    SG->>SG: offset = hmac[19] & 0x0F
    SG->>SG: binCode = extract 4 bytes at offset (31-bit)

    Note over SG: Step 4: Steam Alphabet Mapping
    SG->>SG: GenerateCodeFromBinCode(binCode)
    loop 5 times
        SG->>SG: char = alphabet[binCode % 26]
        SG->>SG: binCode /= 26
    end
    SG-->>SG: "D57RM"

    SG-->>Caller: "D57RM"
```

## Step-by-Step Execution

### Step 1: Base32 Decode (`EncodeToBase32`)

**Input:** `totpKey` — Base32 string (e.g., `"JBSWY3DPEHPK3PXP"`)

**Process:**
```csharp
string bits = string.Concat(
    source
        .ToUpperInvariant()
        .Select(character => Convert.ToString(GetBase32Value(character), 2).PadLeft(5, '0')));

byte[] bytes = new byte[bits.Length / 8];

for (int index = 0; index < bytes.Length; index += 1)
{
    bytes[index] = Convert.ToByte(bits.Substring(index * 8, 8), 2);
}

return bytes;
```

**Details:**
| Sub-step | Operation | Example |
|----------|-----------|---------|
| 1.1 | Uppercase input | `"JBSWY3DPEHPK3PXP"` |
| 1.2 | Map each char to 5-bit index | `J=9, B=1, S=18, W=22, Y=24, 3=3, ...` |
| 1.3 | Convert to 5-bit binary | `9="01001", 1="00001", 18="10010", ...` |
| 1.4 | Concatenate all bits | `"0100100001100101011011000..."` (80 bits) |
| 1.5 | Split into 8-bit bytes | 10 bytes: `[0x48, 0x89, 0x6B, ...]` |

**Output:** `byte[] securityToken` (10 bytes for 16-char secret)

**Error conditions:**
- Null input → `ArgumentNullException` from `ArgumentException.ThrowIfNullOrWhiteSpace`
- Blank input is rejected before decoding by `ArgumentException.ThrowIfNullOrWhiteSpace`
- Invalid character → `GetBase32Value` throws `FormatException`
- Lowercase characters are normalised with `ToUpperInvariant`

### Step 2: Time Step Retrieval (`ITimeStepProvider.GetCurrentTimeStep`)

**Default Implementation (`TimeStepProvider`):**
```csharp
public long GetCurrentTimeStep()
    => DateTimeExtensions.GetElapsedUnixTime(DateTime.UtcNow).Ticks / Interval.Ticks;
```

**Process:**
| Sub-step | Operation |
|----------|-----------|
| 2.1 | Get current UTC time: `DateTime.UtcNow` |
| 2.2 | Calculate elapsed since Unix epoch: `DateTimeExtensions.GetElapsedUnixTime` |
| 2.3 | Convert to ticks: `.Ticks` |
| 2.4 | Divide by 30-second interval ticks: `/ TimeSpan.FromSeconds(30).Ticks` |

**Output:** `long timeStep` (e.g., `1234567`)

**Test Implementation (`FixedTimeStepProvider`):**
```csharp
public long GetCurrentTimeStep() => value; // Returns constructor argument
```

### Step 3: HMAC-SHA1 + Dynamic Truncation (`ComputeTotp`)

**Input:** `securityToken` (byte[]), `timeStep` (long)

**Process:**
```csharp
var bytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder((long)currentTimeStep));
var hmac = algorithm.ComputeHash(bytes);
byte offset = (byte)(hmac[19] & 15);

int binCode =
    ((hmac[offset] & 127) << 24) |
    ((hmac[offset + 1] & 255) << 16) |
    ((hmac[offset + 2] & 255) << 8) |
    (hmac[offset + 3] & 255);
```

**Details:**
| Sub-step | Operation | Detail |
|----------|-----------|--------|
| 3.1 | Convert timeStep to big-endian bytes | `IPAddress.HostToNetworkOrder` → 8 bytes |
| 3.2 | Compute HMAC-SHA1 | `HMACSHA1.ComputeHash(bytes)` → 20 bytes |
| 3.3 | Calculate offset | `hmac[19] & 0x0F` → 0-15 |
| 3.4 | Extract 4 bytes at offset | `hmac[offset]` to `hmac[offset+3]` |
| 3.5 | Build 31-bit integer | Mask MSB of first byte (`& 0x7F`), combine big-endian |

**RFC 4226 Dynamic Truncation:**
```
Offset = HMAC[19] & 0x0F
P = HMAC[Offset] & 0x7F
  HMAC[Offset+1] & 0xFF
  HMAC[Offset+2] & 0xFF
  HMAC[Offset+3] & 0xFF
binCode = (P << 24) | (HMAC[Offset+1] << 16) | (HMAC[Offset+2] << 8) | HMAC[Offset+3]
```

**Output:** `int binCode` (31-bit positive integer, 0 to 2,147,483,647)

### Step 4: Steam Alphabet Mapping (`GenerateCodeFromBinCode`)

**Input:** `binCode` (int)

**Process:**
```csharp
static readonly string AuthenticationCodeAlphabet = "23456789BCDFGHJKMNPQRTVWXY";
static readonly int CodeLength = 5;

string code = string.Empty;
for (int i = 0; i < CodeLength; ++i)
{
    code += AuthenticationCodeAlphabet[binCode % AuthenticationCodeAlphabet.Length];
    binCode /= AuthenticationCodeAlphabet.Length;
}
return code;
```

**Details:**
| Iteration | Operation | Example (binCode=123456789) |
|-----------|-----------|------------------------------|
| 1 | `binCode % 26` → index | 123456789 % 26 = 15 → 'K' |
| 1 | `binCode /= 26` | 123456789 / 26 = 4748338 |
| 2 | `binCode % 26` → index | 4748338 % 26 = 24 → 'X' |
| 2 | `binCode /= 26` | 4748338 / 26 = 182628 |
| 3 | `binCode % 26` → index | 182628 % 26 = 20 → 'R' |
| 3 | `binCode /= 26` | 182628 / 26 = 7024 |
| 4 | `binCode % 26` → index | 7024 % 26 = 4 → '6' |
| 4 | `binCode /= 26` | 7024 / 26 = 270 |
| 5 | `binCode % 26` → index | 270 % 26 = 10 → 'D' |
| Result | Concatenated (least significant first) | `KXR6D` (illustrative) |

**Output:** 5-character string from Steam alphabet

**Alphabet:** `23456789BCDFGHJKMNPQRTVWXY` (26 characters, excludes 0,1,8,I,L,O,U,Z)

## Complete Example Trace

**Input:** `totpKey = "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3"`, `timeStep = 613`

| Step | Value |
|------|-------|
| Base32 decode | 20-byte key |
| Time step | 613 |
| Time step bytes (BE) | `00 00 00 00 00 00 02 65` |
| HMAC-SHA1 | Computed from the decoded key and time-step bytes |
| Dynamic truncation | Selects the 31-bit value using the HMAC offset |
| Code generation | Repeated `% 26` and `/ 26` produce the 5-character code |
| **Result** | **`D57RM`** |

## Error Paths

| Error | Location | Behaviour |
|-------|----------|-----------|
| Null `totpKey` | `GenerateAuthenticationCode` input guard | `ArgumentNullException` |
| Blank `totpKey` | `GenerateAuthenticationCode` input guard | `ArgumentException` |
| Invalid Base32 character | `GetBase32Value` | `FormatException` |
| `ITimeStepProvider` throws | `ComputeTotp` → `GetCurrentTimeStep()` | Exception propagates to caller |
| `HMACSHA1` fails | `ComputeTotp` → `ComputeHash` | `CryptographicException` propagates |

## Thread Safety Analysis

- **No shared mutable state** — all fields are `readonly` or local variables
- **`HMACSHA1` created per-call** — `using` statement ensures disposal
- **`ITimeStepProvider` contract** — implementations must be thread-safe
- **Result:** Safe for concurrent calls from multiple threads

## Performance Profile

| Phase | Typical Time | Allocations |
|-------|--------------|-------------|
| Base32 decode | ~5-10 μs | ~200 bytes (strings, byte[]) |
| Time step | ~1-2 μs | Minimal |
| HMAC-SHA1 | ~10-20 μs | byte[8] + byte[20] |
| Truncation | ~1 μs | None |
| Alphabet mapping | ~2-5 μs | 5 string concatenations |
| **Total** | **~20-40 μs** | **~300 bytes** |

## Test Verification Points

The flow is verified by `SteamGuardTests.GivenSteamGuard_WhenGeneratingAnAuthenticationCode_ThenTheCorrectCodeIsReturned` with these test vectors:

| Secret | Time Step | Expected Code |
|--------|-----------|---------------|
| `DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3` | 613 | `D57RM` |
| `E4VVBJK7RU43Q2V1VSZC14BXMMH3ZLPB` | 1 | `P8JF7` |
| `E4VVBJK7RU43Q2V1VSZC14BXMMH3ZLPB` | 3 | `58XVX` |
| `E4VVBJK7RU43Q2V1VSZC14BXMMH3ZLPB` | 54600835 | `W32KJ` |
| `SQUTXBT56XIDXZ63UBVVMK3ORG4ZDRCF` | 873 | `W28WD` |
| `TY1YEH2Y21OCUAEIJ47AV8E068W8HUEM` | 1 | `XQ4CH` |
| `TY1YEH2Y21OCUAEIJ47AV8E068W8HUEM` | 3 | `58RH6` |
| `TY1YEH2Y21OCUAEIJ47AV8E068W8HUEM` | 54600835 | `7WWPY` |

Additional tests:
- Code length always 5
- Empty or whitespace-only input throws `ArgumentException`
- Null input throws `ArgumentNullException`