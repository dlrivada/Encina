```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.201 μs | 0.0127 μs | 0.0084 μs |  1.06 |    0.01 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.548 μs | 0.0147 μs | 0.0097 μs |  1.70 |    0.01 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.070 μs | 0.0190 μs | 0.0126 μs |  0.99 |    0.01 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.182 μs | 0.0068 μs | 0.0045 μs |  1.05 |    0.00 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.428 μs | 0.0060 μs | 0.0032 μs |  0.69 |    0.00 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.945 μs | 0.0791 μs | 0.0523 μs |  1.89 |    0.02 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.082 μs | 0.0115 μs | 0.0076 μs |  1.00 |    0.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.219 μs | 0.1887 μs | 0.0103 μs |  1.04 |    0.00 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.511 μs | 0.1111 μs | 0.0061 μs |  1.64 |    0.00 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.047 μs | 0.0610 μs | 0.0033 μs |  0.96 |    0.00 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.193 μs | 0.1042 μs | 0.0057 μs |  1.03 |    0.00 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.431 μs | 0.0905 μs | 0.0050 μs |  0.67 |    0.00 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.775 μs | 0.6567 μs | 0.0360 μs |  1.77 |    0.01 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.135 μs | 0.0122 μs | 0.0007 μs |  1.00 |    0.00 | 0.0038 |     456 B |        1.00 |
