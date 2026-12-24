```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,049.1 ns |  2,757.91 ns |   151.17 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.1068 |    3397 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,222.4 ns |  1,833.78 ns |   100.52 ns |  1.02 |    0.02 |    5 |  0.1831 | 0.0916 |    3461 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,661.0 ns |    132.84 ns |     7.28 ns |  0.33 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,322.2 ns |     16.77 ns |     0.92 ns |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,633.0 ns |    855.60 ns |    46.90 ns |  0.58 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     981.5 ns |    112.20 ns |     6.15 ns |  0.12 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 244,274.8 ns | 19,408.19 ns | 1,063.83 ns | 30.36 |    0.51 |    6 | 17.0898 | 0.4883 |  288512 B |       84.93 |
