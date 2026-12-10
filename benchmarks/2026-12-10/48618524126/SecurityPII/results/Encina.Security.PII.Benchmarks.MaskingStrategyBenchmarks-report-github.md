```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 105.13 ns |   3.008 ns | 1.990 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 449.58 ns |   7.704 ns | 5.096 ns |  4.28 |    0.09 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 529.30 ns |   9.985 ns | 6.604 ns |  5.04 |    0.11 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 445.20 ns |   7.174 ns | 4.745 ns |  4.24 |    0.09 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 189.43 ns |   4.399 ns | 2.910 ns |  1.80 |    0.04 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 136.46 ns |   5.773 ns | 3.819 ns |  1.30 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 237.75 ns |   3.786 ns | 2.504 ns |  2.26 |    0.05 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 193.92 ns |   4.306 ns | 2.848 ns |  1.85 |    0.04 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  67.00 ns |   1.054 ns | 0.697 ns |  0.64 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  76.81 ns |   1.630 ns | 1.078 ns |  0.73 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 111.99 ns |   4.089 ns | 2.704 ns |  1.07 |    0.03 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 621.30 ns |   9.101 ns | 6.020 ns |  5.91 |    0.12 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |            |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           | 108.44 ns |  16.546 ns | 0.907 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 446.24 ns |   7.016 ns | 0.385 ns |  4.12 |    0.03 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 517.95 ns |  32.467 ns | 1.780 ns |  4.78 |    0.04 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 433.43 ns |  21.065 ns | 1.155 ns |  4.00 |    0.03 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 187.43 ns |  41.396 ns | 2.269 ns |  1.73 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           | 131.28 ns |  34.034 ns | 1.866 ns |  1.21 |    0.02 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 220.48 ns |  17.234 ns | 0.945 ns |  2.03 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 187.48 ns |  25.787 ns | 1.413 ns |  1.73 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  67.38 ns |  22.784 ns | 1.249 ns |  0.62 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  76.39 ns |  26.507 ns | 1.453 ns |  0.70 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           | 113.90 ns |  11.504 ns | 0.631 ns |  1.05 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 622.42 ns | 127.857 ns | 7.008 ns |  5.74 |    0.07 | 0.0229 |     384 B |        1.71 |
