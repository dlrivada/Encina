```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     | 3           |  2.167 μs | 0.0535 μs | 0.0354 μs |  1.28 |    0.03 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  2.171 μs | 0.0333 μs | 0.0221 μs |  1.28 |    0.02 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  2.161 μs | 0.0218 μs | 0.0144 μs |  1.28 |    0.02 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 3           | 31.376 μs | 0.0768 μs | 0.0508 μs | 18.57 |    0.23 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  1.690 μs | 0.0327 μs | 0.0216 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     | 3           |  3.642 μs | 0.0965 μs | 0.0638 μs |  2.16 |    0.04 | 0.2098 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     | 3           |  1.823 μs | 0.0353 μs | 0.0210 μs |  1.08 |    0.02 | 0.1087 |    1.8 KB |        1.03 |
|                            |            |                |             |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | MediumRun  | 15             | 2           | 10          |  2.122 μs | 0.0167 μs | 0.0250 μs |  1.24 |    0.02 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | MediumRun  | 15             | 2           | 10          |  2.182 μs | 0.0239 μs | 0.0358 μs |  1.27 |    0.03 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | MediumRun  | 15             | 2           | 10          |  2.185 μs | 0.0196 μs | 0.0288 μs |  1.28 |    0.02 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | MediumRun  | 15             | 2           | 10          | 31.369 μs | 0.0287 μs | 0.0430 μs | 18.33 |    0.27 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | MediumRun  | 15             | 2           | 10          |  1.712 μs | 0.0178 μs | 0.0255 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | MediumRun  | 15             | 2           | 10          |  3.496 μs | 0.0472 μs | 0.0707 μs |  2.04 |    0.05 | 0.2098 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | MediumRun  | 15             | 2           | 10          |  1.854 μs | 0.0146 μs | 0.0218 μs |  1.08 |    0.02 | 0.1087 |    1.8 KB |        1.03 |
