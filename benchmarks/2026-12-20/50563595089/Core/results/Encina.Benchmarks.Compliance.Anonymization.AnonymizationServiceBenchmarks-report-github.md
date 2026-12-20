```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean         | Error       | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,636.4 ns |   264.10 ns |   378.77 ns |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,714.9 ns |   239.78 ns |   343.89 ns |  1.01 |    0.06 |    5 | 0.0305 | 0.0153 |    2888 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,046.8 ns |    29.87 ns |    41.87 ns |  0.24 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,212.3 ns |     5.96 ns |     8.55 ns |  0.14 |    0.01 |    2 | 0.0038 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,691.1 ns |    30.73 ns |    44.08 ns |  0.43 |    0.02 |    4 | 0.0114 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     905.9 ns |     8.09 ns |    11.34 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 258,775.2 ns | 1,309.65 ns | 1,878.26 ns | 30.02 |    1.28 |    6 | 3.4180 |      - |  288512 B |      102.75 |
