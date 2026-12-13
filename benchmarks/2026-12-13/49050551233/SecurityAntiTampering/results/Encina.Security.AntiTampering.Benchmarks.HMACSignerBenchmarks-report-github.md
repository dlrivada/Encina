```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     | 3           |  3.136 μs | 0.0712 μs | 0.0471 μs |  1.23 |    0.03 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  3.455 μs | 0.0616 μs | 0.0367 μs |  1.36 |    0.03 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  3.431 μs | 0.0635 μs | 0.0378 μs |  1.35 |    0.03 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 3           | 46.009 μs | 0.4550 μs | 0.3010 μs | 18.10 |    0.31 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  2.543 μs | 0.0647 μs | 0.0428 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     | 3           |  5.566 μs | 0.0850 μs | 0.0562 μs |  2.19 |    0.04 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     | 3           |  2.910 μs | 0.0515 μs | 0.0341 μs |  1.14 |    0.02 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | MediumRun  | 15             | 2           | 10          |  3.173 μs | 0.0341 μs | 0.0511 μs |  1.21 |    0.03 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | MediumRun  | 15             | 2           | 10          |  3.484 μs | 0.0391 μs | 0.0586 μs |  1.33 |    0.03 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | MediumRun  | 15             | 2           | 10          |  3.484 μs | 0.0303 μs | 0.0454 μs |  1.33 |    0.03 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | MediumRun  | 15             | 2           | 10          | 45.841 μs | 0.5123 μs | 0.7509 μs | 17.48 |    0.45 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | MediumRun  | 15             | 2           | 10          |  2.623 μs | 0.0347 μs | 0.0519 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | MediumRun  | 15             | 2           | 10          |  5.471 μs | 0.0481 μs | 0.0719 μs |  2.09 |    0.05 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | MediumRun  | 15             | 2           | 10          |  2.911 μs | 0.0155 μs | 0.0222 μs |  1.11 |    0.02 | 0.0191 |    1.8 KB |        1.03 |
