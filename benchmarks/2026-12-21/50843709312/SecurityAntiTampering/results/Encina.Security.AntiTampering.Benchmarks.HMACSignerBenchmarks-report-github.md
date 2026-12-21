```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  3.869 μs | 0.0344 μs | 0.0205 μs |  1.24 |    0.01 | 0.0687 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  4.081 μs | 0.0382 μs | 0.0253 μs |  1.30 |    0.01 | 0.0687 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  4.122 μs | 0.0408 μs | 0.0243 μs |  1.32 |    0.01 | 0.0687 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 54.126 μs | 0.1353 μs | 0.0805 μs | 17.31 |    0.08 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.127 μs | 0.0242 μs | 0.0144 μs |  1.00 |    0.00 | 0.0687 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  6.583 μs | 0.0151 μs | 0.0079 μs |  2.11 |    0.01 | 0.1373 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  3.477 μs | 0.0304 μs | 0.0201 μs |  1.11 |    0.01 | 0.0725 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  3.883 μs | 0.0774 μs | 0.0042 μs |  1.23 |    0.01 | 0.0687 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  4.161 μs | 1.2743 μs | 0.0698 μs |  1.32 |    0.02 | 0.0687 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  4.098 μs | 0.1499 μs | 0.0082 μs |  1.30 |    0.01 | 0.0687 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 54.184 μs | 1.9383 μs | 0.1062 μs | 17.17 |    0.13 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  3.156 μs | 0.4969 μs | 0.0272 μs |  1.00 |    0.00 | 0.0687 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  6.619 μs | 0.2691 μs | 0.0148 μs |  2.10 |    0.02 | 0.1373 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  3.473 μs | 1.2000 μs | 0.0658 μs |  1.10 |    0.02 | 0.0725 |    1.8 KB |        1.03 |
