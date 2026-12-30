```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,296.7 ns | 2,944.09 ns | 161.38 ns |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,529.8 ns | 1,511.69 ns |  82.86 ns |  1.03 |    0.02 |    5 |  0.1831 | 0.1068 |    3463 B |        1.24 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,699.4 ns |   407.24 ns |  22.32 ns |  0.33 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,329.6 ns |    52.87 ns |   2.90 ns |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,641.4 ns |   827.20 ns |  45.34 ns |  0.56 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     956.4 ns |    78.21 ns |   4.29 ns |  0.12 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 240,003.9 ns | 4,155.91 ns | 227.80 ns | 28.93 |    0.48 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
