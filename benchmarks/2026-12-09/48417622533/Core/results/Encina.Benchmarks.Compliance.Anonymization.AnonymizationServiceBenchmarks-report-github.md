```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,642.6 ns |  3,197.9 ns |   175.29 ns |  1.00 |    0.00 |    5 |  0.2136 | 0.1221 |    4000 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,829.8 ns |  3,216.7 ns |   176.32 ns |  1.02 |    0.03 |    5 |  0.2136 | 0.1221 |    4067 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,682.0 ns |    192.5 ns |    10.55 ns |  0.31 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,381.5 ns |    511.1 ns |    28.01 ns |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.10 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5,023.2 ns |    224.2 ns |    12.29 ns |  0.58 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     952.3 ns |    176.6 ns |     9.68 ns |  0.11 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 248,204.6 ns | 23,369.5 ns | 1,280.96 ns | 28.73 |    0.52 |    6 | 17.0898 | 0.4883 |  288512 B |       72.13 |
