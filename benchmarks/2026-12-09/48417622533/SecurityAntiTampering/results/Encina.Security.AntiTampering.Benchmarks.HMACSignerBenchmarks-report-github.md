```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.38 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  2.364 μs | 0.0071 μs | 0.0042 μs |  1.27 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.597 μs | 0.0119 μs | 0.0079 μs |  1.40 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.572 μs | 0.0048 μs | 0.0028 μs |  1.39 |    0.00 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 37.156 μs | 0.0640 μs | 0.0381 μs | 20.02 |    0.03 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  1.856 μs | 0.0044 μs | 0.0026 μs |  1.00 |    0.00 | 0.0210 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  3.921 μs | 0.0195 μs | 0.0129 μs |  2.11 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  2.030 μs | 0.0030 μs | 0.0020 μs |  1.09 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  2.364 μs | 0.0475 μs | 0.0026 μs |  1.28 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  2.579 μs | 0.0862 μs | 0.0047 μs |  1.39 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  2.602 μs | 0.0533 μs | 0.0029 μs |  1.41 |    0.00 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 37.060 μs | 2.4294 μs | 0.1332 μs | 20.04 |    0.06 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  1.849 μs | 0.0128 μs | 0.0007 μs |  1.00 |    0.00 | 0.0210 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  3.869 μs | 0.0241 μs | 0.0013 μs |  2.09 |    0.00 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  2.048 μs | 0.1065 μs | 0.0058 μs |  1.11 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
