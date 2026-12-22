```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,709.6 ns |  3,634.36 ns |   199.21 ns |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9,193.6 ns |  3,175.59 ns |   174.06 ns |  1.06 |    0.03 |    5 |  0.1831 | 0.0916 |    3474 B |        1.24 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,705.1 ns |    229.68 ns |    12.59 ns |  0.31 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,363.5 ns |     48.77 ns |     2.67 ns |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,665.6 ns |    158.46 ns |     8.69 ns |  0.54 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     981.8 ns |    143.65 ns |     7.87 ns |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 245,947.4 ns | 20,444.23 ns | 1,120.62 ns | 28.25 |    0.57 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
