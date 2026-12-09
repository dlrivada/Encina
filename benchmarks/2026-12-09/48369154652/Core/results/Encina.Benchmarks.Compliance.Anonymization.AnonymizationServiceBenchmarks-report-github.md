```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.768 μs |  2.7317 μs | 0.1497 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3391 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.033 μs |  3.6003 μs | 0.1973 μs |  1.02 |    0.02 |    5 |  0.1678 | 0.0763 |    2872 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.437 μs |  2.6656 μs | 0.1461 μs |  0.32 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.787 μs |  0.0212 μs | 0.0012 μs |  0.17 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.044 μs |  0.2831 μs | 0.0155 μs |  0.56 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.418 μs |  0.1118 μs | 0.0061 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 323.420 μs | 54.9263 μs | 3.0107 μs | 30.04 |    0.44 |    6 | 17.0898 | 0.4883 |  288512 B |       85.08 |
