```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.007 μs |  2.3645 μs | 0.1296 μs |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.192 μs |  3.4566 μs | 0.1895 μs |  1.02 |    0.02 |    5 |  0.1678 | 0.0763 |    2872 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.441 μs |  0.1035 μs | 0.0057 μs |  0.31 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.785 μs |  0.0292 μs | 0.0016 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.139 μs |  0.7984 μs | 0.0438 μs |  0.56 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.426 μs |  0.1207 μs | 0.0066 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 337.916 μs | 49.5453 μs | 2.7157 μs | 30.70 |    0.38 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
