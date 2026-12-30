```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.243 μs |  8.3980 μs | 0.4603 μs |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.452 μs |  4.5951 μs | 0.2519 μs |  1.02 |    0.04 |    5 |  0.2136 | 0.1221 |    4076 B |        1.46 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.432 μs |  0.3225 μs | 0.0177 μs |  0.31 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.747 μs |  0.0288 μs | 0.0016 μs |  0.16 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.058 μs |  0.1061 μs | 0.0058 μs |  0.54 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.352 μs |  0.0355 μs | 0.0019 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 337.059 μs | 27.9599 μs | 1.5326 μs | 30.01 |    1.09 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
