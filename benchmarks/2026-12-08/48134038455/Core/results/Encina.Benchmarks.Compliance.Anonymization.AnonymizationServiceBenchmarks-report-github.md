```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.884 μs |  4.5274 μs | 0.2482 μs |  1.00 |    0.00 |    5 |  0.1984 | 0.0610 |    3472 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.981 μs |  1.6669 μs | 0.0914 μs |  1.01 |    0.03 |    5 |  0.1984 | 0.0610 |    3544 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.694 μs |  0.1235 μs | 0.0068 μs |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.397 μs |  0.0392 μs | 0.0021 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.717 μs |  0.5853 μs | 0.0321 μs |  0.53 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.110 μs |  0.7599 μs | 0.0417 μs |  0.12 |    0.01 |    1 |  0.0534 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 243.197 μs | 75.8900 μs | 4.1598 μs | 27.39 |    0.79 |    6 | 17.0898 | 0.4883 |  288512 B |       83.10 |
