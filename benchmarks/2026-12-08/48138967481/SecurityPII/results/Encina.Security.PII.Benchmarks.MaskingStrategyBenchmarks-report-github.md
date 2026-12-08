```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  81.12 ns |   2.424 ns | 1.603 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 357.56 ns |   9.527 ns | 6.302 ns |  4.41 |    0.11 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 424.50 ns |  11.514 ns | 7.616 ns |  5.23 |    0.13 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 352.56 ns |   7.037 ns | 4.655 ns |  4.35 |    0.10 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 158.34 ns |   6.765 ns | 4.474 ns |  1.95 |    0.06 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  93.16 ns |   3.201 ns | 1.905 ns |  1.15 |    0.03 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 194.71 ns |   3.228 ns | 1.921 ns |  2.40 |    0.05 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 147.96 ns |   3.240 ns | 2.143 ns |  1.82 |    0.04 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  50.05 ns |   1.054 ns | 0.697 ns |  0.62 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  57.57 ns |   0.695 ns | 0.364 ns |  0.71 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  88.05 ns |   4.120 ns | 2.725 ns |  1.09 |    0.04 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 479.74 ns |   8.041 ns | 5.318 ns |  5.92 |    0.13 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |            |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  81.38 ns |  83.093 ns | 4.555 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 380.41 ns | 127.859 ns | 7.008 ns |  4.68 |    0.24 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 441.23 ns | 130.472 ns | 7.152 ns |  5.43 |    0.27 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 388.56 ns |  79.285 ns | 4.346 ns |  4.78 |    0.23 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 158.01 ns |  38.721 ns | 2.122 ns |  1.95 |    0.10 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  91.68 ns |  46.227 ns | 2.534 ns |  1.13 |    0.06 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 197.29 ns |  84.337 ns | 4.623 ns |  2.43 |    0.13 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 141.37 ns |  21.009 ns | 1.152 ns |  1.74 |    0.08 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  46.47 ns |  11.053 ns | 0.606 ns |  0.57 |    0.03 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  59.10 ns |  28.358 ns | 1.554 ns |  0.73 |    0.04 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  87.36 ns |  21.519 ns | 1.180 ns |  1.08 |    0.05 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 477.27 ns |  28.947 ns | 1.587 ns |  5.88 |    0.28 | 0.0038 |     384 B |        1.71 |
