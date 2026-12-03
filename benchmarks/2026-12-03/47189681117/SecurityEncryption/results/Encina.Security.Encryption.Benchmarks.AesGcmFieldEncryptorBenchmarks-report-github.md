```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.334 μs | 0.0131 μs | 0.0078 μs |  1.07 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.737 μs | 0.0068 μs | 0.0041 μs |  1.71 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.206 μs | 0.0090 μs | 0.0059 μs |  1.01 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.302 μs | 0.0141 μs | 0.0093 μs |  1.05 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.535 μs | 0.0042 μs | 0.0028 μs |  0.70 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 4.106 μs | 0.0202 μs | 0.0133 μs |  1.88 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.189 μs | 0.0132 μs | 0.0087 μs |  1.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.328 μs | 0.1546 μs | 0.0085 μs |  1.06 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.747 μs | 0.0487 μs | 0.0027 μs |  1.71 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.169 μs | 0.1320 μs | 0.0072 μs |  0.99 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.286 μs | 0.2642 μs | 0.0145 μs |  1.04 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.529 μs | 0.0741 μs | 0.0041 μs |  0.70 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 4.129 μs | 0.3656 μs | 0.0200 μs |  1.88 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.193 μs | 0.1071 μs | 0.0059 μs |  1.00 | 0.0038 |     456 B |        1.00 |
