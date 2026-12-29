```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  69.81 ns |   0.865 ns | 0.514 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 319.73 ns |   3.540 ns | 2.341 ns |  4.58 |    0.05 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 372.56 ns |   2.002 ns | 1.191 ns |  5.34 |    0.04 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 302.87 ns |   2.129 ns | 1.409 ns |  4.34 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 135.23 ns |   0.889 ns | 0.465 ns |  1.94 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  81.75 ns |   0.808 ns | 0.534 ns |  1.17 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 166.38 ns |   1.273 ns | 0.842 ns |  2.38 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 122.34 ns |   1.287 ns | 0.851 ns |  1.75 |    0.02 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  43.69 ns |   0.851 ns | 0.563 ns |  0.63 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  52.71 ns |   1.441 ns | 0.953 ns |  0.76 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  78.32 ns |   2.963 ns | 1.960 ns |  1.12 |    0.03 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 429.36 ns |   2.258 ns | 1.344 ns |  6.15 |    0.05 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |            |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  69.74 ns |  16.732 ns | 0.917 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 322.93 ns |  23.544 ns | 1.290 ns |  4.63 |    0.06 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 376.58 ns |  15.232 ns | 0.835 ns |  5.40 |    0.06 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 316.50 ns |  90.530 ns | 4.962 ns |  4.54 |    0.08 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 150.83 ns |  11.284 ns | 0.618 ns |  2.16 |    0.03 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  82.03 ns |  20.567 ns | 1.127 ns |  1.18 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 167.67 ns |  29.836 ns | 1.635 ns |  2.40 |    0.03 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 124.48 ns |  19.880 ns | 1.090 ns |  1.79 |    0.02 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  47.09 ns |  35.571 ns | 1.950 ns |  0.68 |    0.03 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  53.66 ns |   9.329 ns | 0.511 ns |  0.77 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  83.61 ns | 127.020 ns | 6.962 ns |  1.20 |    0.09 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 433.49 ns |  13.041 ns | 0.715 ns |  6.22 |    0.07 | 0.0043 |     384 B |        1.71 |
