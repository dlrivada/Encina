```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.55GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,822.3 ns |  7,624.96 ns | 417.95 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3400 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,366.3 ns |  2,023.05 ns | 110.89 ns |  0.95 |    0.04 |    5 |  0.1831 | 0.1068 |    3467 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,657.3 ns |    815.29 ns |  44.69 ns |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,382.6 ns |    150.83 ns |   8.27 ns |  0.16 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,783.3 ns |  2,790.37 ns | 152.95 ns |  0.54 |    0.03 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     972.6 ns |     65.98 ns |   3.62 ns |  0.11 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 240,442.3 ns | 17,766.52 ns | 973.84 ns | 27.30 |    1.13 |    6 | 17.0898 | 0.4883 |  288512 B |       84.86 |
