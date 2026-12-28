```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  3.410 μs | 0.0151 μs | 0.0100 μs |  1.15 |    0.01 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.692 μs | 0.0066 μs | 0.0039 μs |  1.25 |    0.01 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.783 μs | 0.0248 μs | 0.0164 μs |  1.28 |    0.01 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 44.295 μs | 0.1633 μs | 0.1080 μs | 14.99 |    0.07 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.955 μs | 0.0224 μs | 0.0133 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  6.107 μs | 0.0096 μs | 0.0063 μs |  2.07 |    0.01 | 0.2060 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  3.010 μs | 0.0183 μs | 0.0121 μs |  1.02 |    0.01 | 0.1068 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  3.428 μs | 0.2939 μs | 0.0161 μs |  1.22 |    0.01 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  3.737 μs | 0.0473 μs | 0.0026 μs |  1.33 |    0.01 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  3.729 μs | 0.2594 μs | 0.0142 μs |  1.33 |    0.01 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 44.175 μs | 1.0563 μs | 0.0579 μs | 15.72 |    0.08 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  2.809 μs | 0.2764 μs | 0.0151 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  5.753 μs | 0.4450 μs | 0.0244 μs |  2.05 |    0.01 | 0.2060 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  3.000 μs | 0.0379 μs | 0.0021 μs |  1.07 |    0.01 | 0.1068 |    1.8 KB |        1.03 |
