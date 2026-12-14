```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  3.979 μs |  0.0859 μs | 0.0568 μs |  1.27 |    0.02 | 0.0687 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  4.094 μs |  0.0377 μs | 0.0225 μs |  1.31 |    0.01 | 0.0687 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  4.166 μs |  0.0802 μs | 0.0477 μs |  1.33 |    0.02 | 0.0687 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 54.423 μs |  0.5663 μs | 0.3370 μs | 17.36 |    0.14 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.135 μs |  0.0293 μs | 0.0194 μs |  1.00 |    0.00 | 0.0687 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  6.629 μs |  0.0436 μs | 0.0259 μs |  2.11 |    0.01 | 0.1373 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  3.493 μs |  0.0138 μs | 0.0091 μs |  1.11 |    0.01 | 0.0725 |    1.8 KB |        1.03 |
|                            |            |                |             |           |            |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  3.993 μs |  2.1971 μs | 0.1204 μs |  1.26 |    0.03 | 0.0687 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  4.162 μs |  0.1220 μs | 0.0067 μs |  1.31 |    0.00 | 0.0687 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  4.163 μs |  0.3417 μs | 0.0187 μs |  1.31 |    0.01 | 0.0687 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 54.475 μs | 11.8509 μs | 0.6496 μs | 17.15 |    0.18 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  3.176 μs |  0.0845 μs | 0.0046 μs |  1.00 |    0.00 | 0.0687 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  6.592 μs |  0.2961 μs | 0.0162 μs |  2.08 |    0.01 | 0.1373 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  3.601 μs |  1.7057 μs | 0.0935 μs |  1.13 |    0.03 | 0.0725 |    1.8 KB |        1.03 |
