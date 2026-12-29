```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.877 μs |  3.5240 μs | 0.1932 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3400 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.833 μs |  3.3897 μs | 0.1858 μs |  1.00 |    0.03 |    5 |  0.1678 | 0.0763 |    2872 B |        0.84 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.689 μs |  0.2967 μs | 0.0163 μs |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.366 μs |  0.3186 μs | 0.0175 μs |  0.15 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.678 μs |  0.4851 μs | 0.0266 μs |  0.53 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.000 μs |  0.2385 μs | 0.0131 μs |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 243.761 μs | 25.7086 μs | 1.4092 μs | 27.47 |    0.54 |    6 | 17.0898 | 0.4883 |  288512 B |       84.86 |
