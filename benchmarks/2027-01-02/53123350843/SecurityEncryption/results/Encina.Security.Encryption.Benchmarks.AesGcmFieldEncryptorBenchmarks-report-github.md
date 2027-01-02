```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     |  7.955 μs | 0.0294 μs | 0.0175 μs |  1.09 |    0.00 | 0.0916 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 13.732 μs | 0.0808 μs | 0.0481 μs |  1.88 |    0.01 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     |  7.104 μs | 0.0400 μs | 0.0238 μs |  0.97 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     |  7.375 μs | 0.0612 μs | 0.0405 μs |  1.01 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     |  6.027 μs | 0.0360 μs | 0.0238 μs |  0.82 |    0.00 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     |  9.798 μs | 0.1721 μs | 0.1024 μs |  1.34 |    0.01 | 0.7935 | 0.0305 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     |  7.310 μs | 0.0399 μs | 0.0264 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
|                         |            |                |             |           |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           |  7.478 μs | 0.4872 μs | 0.0267 μs |  1.02 |    0.00 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 13.477 μs | 0.4267 μs | 0.0234 μs |  1.84 |    0.00 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           |  7.130 μs | 0.0824 μs | 0.0045 μs |  0.97 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           |  7.466 μs | 0.3015 μs | 0.0165 μs |  1.02 |    0.00 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | ShortRun   | 3              | 1           |  6.399 μs | 0.2700 μs | 0.0148 μs |  0.87 |    0.00 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 10.246 μs | 6.9535 μs | 0.3811 μs |  1.40 |    0.05 | 0.7935 | 0.0153 |   13288 B |       12.68 |
| EncryptString_Short     | ShortRun   | 3              | 1           |  7.326 μs | 0.2166 μs | 0.0119 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
