```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|------------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.212 μs |   2.9660 μs | 0.1626 μs |  1.00 |    0.00 |    4 |  0.2289 | 0.0916 |    4062 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.365 μs |   5.0242 μs | 0.2754 μs |  1.01 |    0.02 |    4 |  0.2289 | 0.0916 |    4141 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.806 μs |   0.8179 μs | 0.0448 μs |  0.34 |    0.01 |    2 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.785 μs |   0.1334 μs | 0.0073 μs |  0.16 |    0.00 |    1 |  0.0229 |      - |     384 B |        0.09 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.196 μs |   0.1321 μs | 0.0072 μs |  0.55 |    0.01 |    3 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.542 μs |   0.0622 μs | 0.0034 μs |  0.14 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 327.636 μs | 113.7986 μs | 6.2377 μs | 29.23 |    0.61 |    5 | 17.0898 | 0.4883 |  288512 B |       71.03 |
