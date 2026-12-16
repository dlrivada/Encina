```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  3.347 μs | 0.0231 μs | 0.0153 μs |  1.24 |    0.01 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.645 μs | 0.0178 μs | 0.0117 μs |  1.35 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.651 μs | 0.0270 μs | 0.0161 μs |  1.36 |    0.01 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 48.319 μs | 0.0491 μs | 0.0325 μs | 17.94 |    0.04 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.693 μs | 0.0091 μs | 0.0054 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  5.635 μs | 0.0558 μs | 0.0292 μs |  2.09 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  2.913 μs | 0.0365 μs | 0.0217 μs |  1.08 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  3.334 μs | 0.2529 μs | 0.0139 μs |  1.25 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  3.617 μs | 0.0859 μs | 0.0047 μs |  1.36 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  3.627 μs | 0.0788 μs | 0.0043 μs |  1.36 |    0.00 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 48.550 μs | 8.0458 μs | 0.4410 μs | 18.27 |    0.15 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  2.657 μs | 0.0947 μs | 0.0052 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  5.635 μs | 1.1489 μs | 0.0630 μs |  2.12 |    0.02 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  2.970 μs | 1.0304 μs | 0.0565 μs |  1.12 |    0.02 | 0.0191 |    1.8 KB |        1.03 |
