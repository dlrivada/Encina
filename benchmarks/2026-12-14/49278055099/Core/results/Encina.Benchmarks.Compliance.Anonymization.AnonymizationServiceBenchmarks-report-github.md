```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,503.1 ns |   5,292.7 ns |   290.11 ns |  1.00 |    0.00 |    5 |  0.1678 | 0.0839 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   6,966.5 ns |   5,228.7 ns |   286.60 ns |  0.93 |    0.05 |    5 |  0.1831 | 0.0916 |    3473 B |        1.24 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,205.8 ns |     391.2 ns |    21.44 ns |  0.29 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,102.3 ns |     128.4 ns |     7.04 ns |  0.15 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,892.2 ns |     482.9 ns |    26.47 ns |  0.52 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     750.4 ns |     256.4 ns |    14.05 ns |  0.10 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 186,547.7 ns | 116,690.5 ns | 6,396.20 ns | 24.89 |    1.13 |    6 | 17.0898 | 0.4883 |  288512 B |      102.75 |
