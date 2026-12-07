```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.661 μs | 2.7267 μs | 0.1495 μs |  1.00 |    0.00 |    4 |  0.2289 | 0.0916 |    4073 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.895 μs | 1.9028 μs | 0.1043 μs |  1.02 |    0.01 |    4 |  0.2289 | 0.0916 |    4142 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.745 μs | 0.0261 μs | 0.0014 μs |  0.32 |    0.00 |    2 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.811 μs | 0.4406 μs | 0.0242 μs |  0.16 |    0.00 |    1 |  0.0229 |      - |     384 B |        0.09 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.791 μs | 0.2939 μs | 0.0161 μs |  0.58 |    0.01 |    3 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.516 μs | 0.0216 μs | 0.0012 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 325.922 μs | 6.8871 μs | 0.3775 μs | 27.95 |    0.31 |    5 | 17.0898 | 0.4883 |  288512 B |       70.84 |
