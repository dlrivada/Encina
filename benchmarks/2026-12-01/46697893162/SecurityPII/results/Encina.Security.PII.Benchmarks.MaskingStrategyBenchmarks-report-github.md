```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  99.20 ns |   1.002 ns | 0.596 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 421.65 ns |   0.900 ns | 0.471 ns |  4.25 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 506.19 ns |   2.866 ns | 1.896 ns |  5.10 |    0.03 | 0.0057 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 410.89 ns |   2.770 ns | 1.648 ns |  4.14 |    0.03 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 187.84 ns |   1.811 ns | 1.078 ns |  1.89 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 112.18 ns |   2.108 ns | 1.395 ns |  1.13 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 235.80 ns |   1.627 ns | 1.076 ns |  2.38 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 184.54 ns |   0.855 ns | 0.447 ns |  1.86 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  58.95 ns |   0.167 ns | 0.099 ns |  0.59 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  69.18 ns |   0.396 ns | 0.236 ns |  0.70 |    0.00 | 0.0014 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 110.42 ns |   0.830 ns | 0.494 ns |  1.11 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 548.17 ns |   9.402 ns | 6.219 ns |  5.53 |    0.07 | 0.0038 |     384 B |        1.71 |
|                     |            |                |             |           |            |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  99.11 ns |  18.395 ns | 1.008 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 427.61 ns |   6.804 ns | 0.373 ns |  4.31 |    0.04 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 504.81 ns |  55.723 ns | 3.054 ns |  5.09 |    0.05 | 0.0057 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 415.94 ns |  44.381 ns | 2.433 ns |  4.20 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 191.85 ns |   7.653 ns | 0.420 ns |  1.94 |    0.02 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           | 113.68 ns |  35.310 ns | 1.935 ns |  1.15 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 234.21 ns |   3.787 ns | 0.208 ns |  2.36 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 184.04 ns |  11.047 ns | 0.606 ns |  1.86 |    0.02 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  60.64 ns |   1.220 ns | 0.067 ns |  0.61 |    0.01 | 0.0014 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  69.25 ns |   0.791 ns | 0.043 ns |  0.70 |    0.01 | 0.0014 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           | 108.97 ns |   6.067 ns | 0.333 ns |  1.10 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 549.42 ns | 117.894 ns | 6.462 ns |  5.54 |    0.07 | 0.0038 |     384 B |        1.71 |
