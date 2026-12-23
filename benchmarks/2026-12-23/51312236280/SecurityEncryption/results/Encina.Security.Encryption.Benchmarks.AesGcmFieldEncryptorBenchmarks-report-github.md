```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.109 μs | 0.0210 μs | 0.0139 μs |  1.04 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.452 μs | 0.0169 μs | 0.0112 μs |  1.70 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.018 μs | 0.0127 μs | 0.0084 μs |  0.99 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.115 μs | 0.0183 μs | 0.0121 μs |  1.04 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.399 μs | 0.0020 μs | 0.0012 μs |  0.69 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.229 μs | 0.0284 μs | 0.0188 μs |  1.59 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.036 μs | 0.0090 μs | 0.0060 μs |  1.00 | 0.0038 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.124 μs | 0.1776 μs | 0.0097 μs |  1.05 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.498 μs | 0.1182 μs | 0.0065 μs |  1.73 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.027 μs | 0.2018 μs | 0.0111 μs |  1.00 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.104 μs | 0.0458 μs | 0.0025 μs |  1.04 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.403 μs | 0.0546 μs | 0.0030 μs |  0.69 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.343 μs | 0.4997 μs | 0.0274 μs |  1.65 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.021 μs | 0.2194 μs | 0.0120 μs |  1.00 | 0.0038 |      - |     456 B |        1.00 |
