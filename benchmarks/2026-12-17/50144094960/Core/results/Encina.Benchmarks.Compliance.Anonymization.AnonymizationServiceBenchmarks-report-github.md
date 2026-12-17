```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   6,658.4 ns |  4,133.7 ns |   226.58 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3399 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,651.4 ns |  9,254.1 ns |   507.25 ns |  1.15 |    0.07 |    5 |  0.1678 | 0.0839 |    2888 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,216.4 ns |    655.3 ns |    35.92 ns |  0.33 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,096.4 ns |    108.1 ns |     5.93 ns |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,886.8 ns |    430.0 ns |    23.57 ns |  0.58 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     783.0 ns |    765.9 ns |    41.98 ns |  0.12 |    0.01 |    1 |  0.0544 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 188,308.1 ns | 93,662.2 ns | 5,133.94 ns | 28.30 |    1.07 |    6 | 17.0898 | 0.4883 |  288512 B |       84.88 |
