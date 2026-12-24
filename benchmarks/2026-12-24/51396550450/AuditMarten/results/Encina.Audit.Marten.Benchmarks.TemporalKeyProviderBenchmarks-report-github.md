```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    99.06 ns |    12.091 ns |   0.663 ns |  0.87 |    0.01 |    2 | 0.0037 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    78.76 ns |     8.395 ns |   0.460 ns |  0.69 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,101.66 ns |     5.723 ns |   0.314 ns | 18.50 |    0.11 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,118.51 ns | 2,434.728 ns | 133.456 ns | 18.65 |    1.02 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   113.60 ns |    14.479 ns |   0.794 ns |  1.00 |    0.00 |    2 | 0.0039 |      - |     336 B |        1.00 |
