```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,963.3 ns |  3,058.71 ns |   167.66 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.1068 |    3394 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,205.5 ns |  1,133.26 ns |    62.12 ns |  1.03 |    0.02 |    5 |  0.1678 | 0.0763 |    2872 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,705.1 ns |    538.24 ns |    29.50 ns |  0.34 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,358.1 ns |    121.31 ns |     6.65 ns |  0.17 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,605.3 ns |    120.01 ns |     6.58 ns |  0.58 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     945.9 ns |     25.65 ns |     1.41 ns |  0.12 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 242,158.0 ns | 39,531.08 ns | 2,166.83 ns | 30.42 |    0.60 |    6 | 17.0898 | 0.4883 |  288512 B |       85.01 |
