```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     | 3           |  2.222 μs | 0.0505 μs | 0.0334 μs |  1.25 |    0.02 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  2.338 μs | 0.0558 μs | 0.0369 μs |  1.31 |    0.02 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  2.243 μs | 0.0509 μs | 0.0336 μs |  1.26 |    0.02 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 3           | 33.135 μs | 0.2891 μs | 0.1721 μs | 18.60 |    0.15 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  1.782 μs | 0.0239 μs | 0.0125 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     | 3           |  3.715 μs | 0.1143 μs | 0.0756 μs |  2.09 |    0.04 | 0.2098 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     | 3           |  1.943 μs | 0.0568 μs | 0.0338 μs |  1.09 |    0.02 | 0.1068 |    1.8 KB |        1.03 |
|                            |            |                |             |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | MediumRun  | 15             | 2           | 10          |  2.271 μs | 0.0202 μs | 0.0302 μs |  1.28 |    0.03 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | MediumRun  | 15             | 2           | 10          |  2.331 μs | 0.0192 μs | 0.0281 μs |  1.31 |    0.03 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | MediumRun  | 15             | 2           | 10          |  2.321 μs | 0.0315 μs | 0.0441 μs |  1.31 |    0.03 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | MediumRun  | 15             | 2           | 10          | 32.854 μs | 0.3408 μs | 0.4996 μs | 18.51 |    0.42 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | MediumRun  | 15             | 2           | 10          |  1.776 μs | 0.0202 μs | 0.0303 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | MediumRun  | 15             | 2           | 10          |  3.641 μs | 0.0546 μs | 0.0783 μs |  2.05 |    0.06 | 0.2098 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | MediumRun  | 15             | 2           | 10          |  1.940 μs | 0.0311 μs | 0.0466 μs |  1.09 |    0.03 | 0.1087 |    1.8 KB |        1.03 |
