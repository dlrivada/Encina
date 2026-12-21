```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,745.0 ns |  3,011.92 ns |   165.09 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3399 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,933.1 ns |  2,268.32 ns |   124.33 ns |  1.02 |    0.02 |    5 |  0.1831 | 0.0916 |    3473 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,658.4 ns |    161.40 ns |     8.85 ns |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,336.0 ns |     30.49 ns |     1.67 ns |  0.15 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5,084.9 ns |    626.21 ns |    34.32 ns |  0.58 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     972.2 ns |    134.41 ns |     7.37 ns |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 242,567.3 ns | 20,310.10 ns | 1,113.27 ns | 27.74 |    0.47 |    6 | 17.0898 | 0.4883 |  288512 B |       84.88 |
