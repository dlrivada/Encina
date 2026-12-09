```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.262 μs | 0.0252 μs | 0.0167 μs |  1.07 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 5.358 μs | 0.0189 μs | 0.0125 μs |  1.76 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3.057 μs | 0.0120 μs | 0.0079 μs |  1.00 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.190 μs | 0.0174 μs | 0.0104 μs |  1.05 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.218 μs | 0.0067 μs | 0.0044 μs |  0.73 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 5.246 μs | 0.0445 μs | 0.0294 μs |  1.72 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.044 μs | 0.0088 μs | 0.0058 μs |  1.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.228 μs | 0.1211 μs | 0.0066 μs |  1.06 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 5.307 μs | 0.2356 μs | 0.0129 μs |  1.75 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 3.021 μs | 0.2111 μs | 0.0116 μs |  0.99 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.179 μs | 0.0976 μs | 0.0053 μs |  1.05 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.203 μs | 0.3344 μs | 0.0183 μs |  0.72 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.168 μs | 0.2040 μs | 0.0112 μs |  1.70 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.041 μs | 0.2391 μs | 0.0131 μs |  1.00 | 0.0038 |     456 B |        1.00 |
