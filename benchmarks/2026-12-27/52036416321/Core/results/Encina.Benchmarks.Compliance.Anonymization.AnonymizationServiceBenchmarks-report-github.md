```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|-----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  12.069 μs | 0.3502 μs | 0.5023 μs |  11.946 μs |  1.00 |    0.00 |    5 |  0.1678 | 0.0763 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  12.013 μs | 0.2766 μs | 0.3877 μs |  11.901 μs |  1.00 |    0.05 |    5 |  0.1678 | 0.0763 |    2888 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.551 μs | 0.0779 μs | 0.1142 μs |   3.647 μs |  0.29 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.745 μs | 0.0106 μs | 0.0149 μs |   1.750 μs |  0.14 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.077 μs | 0.0220 μs | 0.0302 μs |   6.086 μs |  0.50 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.377 μs | 0.0126 μs | 0.0188 μs |   1.371 μs |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 325.528 μs | 2.0599 μs | 3.0194 μs | 325.426 μs | 27.02 |    1.10 |    6 | 17.0898 | 0.4883 |  288512 B |      102.75 |
