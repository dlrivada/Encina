```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  3.268 μs | 0.0423 μs | 0.0280 μs |  1.24 |    0.01 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.542 μs | 0.0223 μs | 0.0147 μs |  1.34 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.560 μs | 0.0166 μs | 0.0110 μs |  1.35 |    0.01 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 47.313 μs | 0.3505 μs | 0.2318 μs | 17.93 |    0.10 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.638 μs | 0.0132 μs | 0.0078 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  5.602 μs | 0.0300 μs | 0.0179 μs |  2.12 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  2.947 μs | 0.0060 μs | 0.0035 μs |  1.12 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  3.229 μs | 0.1984 μs | 0.0109 μs |  1.21 |    0.01 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  3.598 μs | 0.2833 μs | 0.0155 μs |  1.35 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  3.574 μs | 0.1877 μs | 0.0103 μs |  1.34 |    0.01 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 48.007 μs | 0.6596 μs | 0.0362 μs | 17.95 |    0.10 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  2.674 μs | 0.3262 μs | 0.0179 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  5.581 μs | 0.4722 μs | 0.0259 μs |  2.09 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  2.942 μs | 0.4541 μs | 0.0249 μs |  1.10 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
