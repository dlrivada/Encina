```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 12.26 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  2.424 μs | 0.0077 μs | 0.0051 μs |  1.26 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.658 μs | 0.0075 μs | 0.0050 μs |  1.38 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.649 μs | 0.0157 μs | 0.0093 μs |  1.38 |    0.01 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 37.035 μs | 0.2140 μs | 0.1416 μs | 19.26 |    0.09 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  1.923 μs | 0.0098 μs | 0.0058 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  4.088 μs | 0.0300 μs | 0.0198 μs |  2.13 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  2.144 μs | 0.0360 μs | 0.0238 μs |  1.12 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  2.408 μs | 0.1977 μs | 0.0108 μs |  1.24 |    0.01 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  2.654 μs | 0.0433 μs | 0.0024 μs |  1.36 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  2.646 μs | 0.0144 μs | 0.0008 μs |  1.36 |    0.01 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 37.021 μs | 1.8516 μs | 0.1015 μs | 19.02 |    0.13 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  1.947 μs | 0.2583 μs | 0.0142 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  4.064 μs | 0.1598 μs | 0.0088 μs |  2.09 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  2.100 μs | 0.1908 μs | 0.0105 μs |  1.08 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
