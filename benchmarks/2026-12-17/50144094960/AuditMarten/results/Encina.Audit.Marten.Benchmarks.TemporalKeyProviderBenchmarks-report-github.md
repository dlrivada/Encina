```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    94.63 ns |    38.364 ns |   2.103 ns |  1.00 |    0.03 |    2 | 0.0037 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    71.63 ns |     7.359 ns |   0.403 ns |  0.75 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,093.36 ns |    50.659 ns |   2.777 ns | 22.05 |    0.36 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,043.40 ns | 6,520.641 ns | 357.418 ns | 21.52 |    3.28 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |    94.96 ns |    32.699 ns |   1.792 ns |  1.00 |    0.00 |    2 | 0.0039 |      - |     336 B |        1.00 |
