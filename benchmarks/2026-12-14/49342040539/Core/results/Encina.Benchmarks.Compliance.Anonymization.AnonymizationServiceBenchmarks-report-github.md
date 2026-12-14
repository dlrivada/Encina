```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,333.1 ns |  7,225.36 ns |   396.05 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.1068 |    3386 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,812.1 ns |  2,961.12 ns |   162.31 ns |  1.06 |    0.05 |    5 |  0.1678 | 0.0763 |    2872 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,886.1 ns |    351.24 ns |    19.25 ns |  0.35 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,365.4 ns |     22.80 ns |     1.25 ns |  0.16 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,642.6 ns |    431.43 ns |    23.65 ns |  0.56 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     992.3 ns |    229.24 ns |    12.57 ns |  0.12 |    0.01 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 244,001.7 ns | 42,108.17 ns | 2,308.09 ns | 29.32 |    1.22 |    6 | 17.0898 | 0.4883 |  288512 B |       85.21 |
