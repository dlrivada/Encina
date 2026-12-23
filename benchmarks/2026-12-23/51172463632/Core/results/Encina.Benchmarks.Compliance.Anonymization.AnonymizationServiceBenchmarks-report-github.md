```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,436.5 ns |  7,419.7 ns | 406.70 ns |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,396.9 ns |  4,822.8 ns | 264.35 ns |  1.00 |    0.06 |    5 |  0.1678 | 0.0763 |    2872 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,268.4 ns |  1,013.9 ns |  55.57 ns |  0.31 |    0.02 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,099.3 ns |    137.8 ns |   7.56 ns |  0.15 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,834.5 ns |    320.0 ns |  17.54 ns |  0.52 |    0.03 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     740.2 ns |    141.3 ns |   7.75 ns |  0.10 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 193,373.8 ns | 15,104.1 ns | 827.91 ns | 26.06 |    1.27 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
